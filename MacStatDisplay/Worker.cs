namespace MacStatDisplay;

using MacStatDisplay.Display;
using MacStatDisplay.Monitor;
using MacStatDisplay.Settings;
using MacStatDisplay.Theme;
using MacStatDisplay.Widgets;

using SkiaSharp;

internal sealed class Worker(ILogger<Worker> log, DisplaySettings settings, ISystemMonitor monitor, IDisplayDriver displayDriver) : BackgroundService
{
    private record struct WidgetPlacement(IWidget Widget, SKRect Rect);

    private DisplayStatus displayStatus;

    //--------------------------------------------------------------------------------
    // Core
    //--------------------------------------------------------------------------------

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        DrawHelper.Initialize();

        var width = displayDriver.Width;
        var height = displayDriver.Height;

        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        var placements = BuildLayout(width, height);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
#pragma warning disable CA1031
                try
                {
                    await RunDisplayLoopAsync(surface, width, height, placements, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    log.ErrorUnknownException(ex);
                }
#pragma warning restore CA1031

                if (!stoppingToken.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(settings.DeviceRetrySeconds), stoppingToken);
                }
            }
        }
        finally
        {
            DrawHelper.Shutdown();
        }
    }

    private async Task RunDisplayLoopAsync(SKSurface surface, int width, int height, WidgetPlacement[] placements, CancellationToken stoppingToken)
    {
        var status = displayDriver.Initialize();
        if ((status != DisplayStatus.Ready) && (status != displayStatus))
        {
            log.WarnDisplayNotReady(status);
        }

        displayStatus = status;
        if (status != DisplayStatus.Ready)
        {
            return;
        }

        var canvas = surface.Canvas;

        monitor.Update();
        RenderDashboard(canvas, width, height, placements);
        displayDriver.Draw(surface);

        var refreshPeriod = settings.RefreshPeriod ?? displayDriver.RefreshIntervalSeconds;

        if (refreshPeriod <= 0)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.UpdatePeriod));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                monitor.Update();
                RenderDashboard(canvas, width, height, placements);
                displayDriver.Draw(surface);
            }
        }
        else
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(refreshPeriod));

            var elapsedSeconds = 0L;
            var nextUpdateSeconds = (long)settings.UpdatePeriod;
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                elapsedSeconds += refreshPeriod;
                if (elapsedSeconds >= nextUpdateSeconds)
                {
                    monitor.Update();
                    RenderDashboard(canvas, width, height, placements);
                    displayDriver.Draw(surface);

                    nextUpdateSeconds = elapsedSeconds + settings.UpdatePeriod;
                }
                else
                {
                    displayDriver.Refresh();
                }
            }
        }
    }

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private WidgetPlacement[] BuildLayout(int width, int height)
    {
        var placements = new List<WidgetPlacement>();

        // Header
        var headerWidget = WidgetFactory.Create(settings.Header.Type);
        headerWidget.Initialize(settings.Header.Parameters);
        var headerRect = new SKRect(Layout.OuterPadding, Layout.OuterPadding, width - Layout.OuterPadding, Layout.OuterPadding + Layout.HeaderHeight);

        placements.Add(new WidgetPlacement(headerWidget, headerRect));

        // Grid
        var gridColumns = settings.Grid.Columns;
        var gridRows = settings.Grid.Rows;

        var gridTop = Layout.OuterPadding + Layout.HeaderHeight + Layout.ContentGap;
        var gridHeight = height - gridTop - Layout.OuterPadding;
        var cellWidth = (float)(width - (Layout.OuterPadding * 2) - (Layout.ContentGap * (gridColumns - 1))) / gridColumns;
        var cellHeight = (float)(gridHeight - (Layout.ContentGap * (gridRows - 1))) / gridRows;

        foreach (var entry in settings.Widgets)
        {
            if ((entry.Column < 0) || (entry.Row < 0) || (entry.ColumnSpan < 1) || (entry.RowSpan < 1) ||
                (entry.Column + entry.ColumnSpan > gridColumns) || (entry.Row + entry.RowSpan > gridRows))
            {
                log.WarnWidgetPlacementOutOfRange(entry.Type, entry.Column, entry.Row, entry.ColumnSpan, entry.RowSpan);
                continue;
            }

            var widget = WidgetFactory.Create(entry.Type);
            widget.Initialize(entry.Parameters);

            var x = Layout.OuterPadding + (entry.Column * (cellWidth + Layout.ContentGap));
            var y = gridTop + (entry.Row * (cellHeight + Layout.ContentGap));
            var w = (cellWidth * entry.ColumnSpan) + (Layout.ContentGap * (entry.ColumnSpan - 1));
            var h = (cellHeight * entry.RowSpan) + (Layout.ContentGap * (entry.RowSpan - 1));

            placements.Add(new WidgetPlacement(widget, new SKRect(x, y, x + w, y + h)));
        }

        return [.. placements];
    }

    private void RenderDashboard(SKCanvas canvas, int width, int height, IEnumerable<WidgetPlacement> placements)
    {
        DrawHelper.DrawBackground(canvas, width, height);

        foreach (var placement in placements)
        {
            placement.Widget.Draw(canvas, placement.Rect, monitor);
        }
    }
}
