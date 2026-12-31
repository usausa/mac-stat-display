namespace MacStatDisplay.Widgets;

using MacStatDisplay.Helpers;
using MacStatDisplay.Monitor;
using MacStatDisplay.Theme;

using SkiaSharp;

internal sealed class NetworkWidget : IWidget
{
    private readonly Dictionary<string, RingBuffer> rxHistory = [];
    private readonly Dictionary<string, RingBuffer> txHistory = [];

    public void Initialize(IReadOnlyDictionary<string, string> parameters)
    {
    }

    public void Draw(SKCanvas canvas, SKRect rect, ISystemMonitor monitor)
    {
        DrawHelper.DrawPanel(canvas, rect);
        DrawHelper.DrawTitle(canvas, rect, "Network Traffic");

        var entries = monitor.NetworkInterfaces;
        if (entries.Count == 0)
        {
            return;
        }

        // Calculate
        var contentTop = rect.Top + Layout.TitleOffsetY + Layout.ContentTopGap;
        var contentBottom = rect.Bottom - Layout.PaddingY;
        var contentH = contentBottom - contentTop;
        var leftX = rect.Left + Layout.PaddingX;
        var rightX = rect.Right - Layout.PaddingX;

        foreach (var e in entries)
        {
            rxHistory.GetOrAdd(e.Name, () => new RingBuffer(Layout.SparklineCapacity)).Push((float)e.RxBytesPerSec);
            txHistory.GetOrAdd(e.Name, () => new RingBuffer(Layout.SparklineCapacity)).Push((float)e.TxBytesPerSec);
        }

        if (rxHistory.Count > entries.Count)
        {
            rxHistory.RemoveWhere(x => entries.All(e => e.Name != x));
            txHistory.RemoveWhere(x => entries.All(e => e.Name != x));
        }

        var count = Math.Clamp((int)(contentH / Layout.SparklineEntryMinHeight), 1, entries.Count);
        DrawHelper.DrawRemainingCount(canvas, rect, entries.Count - count);

        var visibleEntries = count < entries.Count
            ? [.. entries.OrderByDescending(static x => (x.RxBytes + x.TxBytes) > 0).Take(count)]
            : entries;
        var entryH = contentH / count;
        for (var i = 0; i < count; i++)
        {
            var e = visibleEntries[i];
            DrawIfEntry(
                canvas, e.DisplayName ?? e.Name, e.RxBytesPerSec, e.TxBytesPerSec,
                leftX, rightX, contentTop + (i * entryH), entryH,
                rxHistory[e.Name], txHistory[e.Name]);
        }
    }

    private static void DrawIfEntry(
        SKCanvas canvas, string name, double rxBps, double txBps,
        float leftX, float rightX, float entryTop, float entryH,
        RingBuffer rHist, RingBuffer tHist)
    {
        // Name
        var nameFont = DrawHelper.GetFont(FontSize.SubLabel);
        canvas.DrawText(name, leftX, entryTop + Layout.SparklineEntryNameBaseline, SKTextAlign.Left, nameFont, DrawHelper.GetFillPaint(Colors.TextSecondary));

        // Calculate
        var graphAreaTop = entryTop + Layout.SparklineLabelHeight;
        var graphAreaBottom = entryTop + entryH - Layout.SparklineGraphMargin;
        var centerY = graphAreaTop + ((graphAreaBottom - graphAreaTop) / 2f);
        var graphRight = rightX - Layout.SparklineValueColumnWidth;

        var sharedMax = Math.Max(Math.Max(tHist.Max(), rHist.Max()), 1f);

        // Upper
        var txGraphRect = new SKRect(leftX, graphAreaTop, graphRight - Layout.SparklineGraphGap, centerY - Layout.SparklineCenterGap);
        DrawHelper.DrawSparkline(canvas, txGraphRect, tHist, sharedMax, Colors.NetworkUploadAccent);

        // Lower
        var rxGraphRect = new SKRect(leftX, centerY + Layout.SparklineCenterGap, graphRight - Layout.SparklineGraphGap, graphAreaBottom);
        DrawHelper.DrawSparklineInverted(canvas, rxGraphRect, rHist, sharedMax, Colors.NetworkDownloadAccent);

        // Side
        var txText = DrawHelper.FormatSpeed(txBps);
        var rxText = DrawHelper.FormatSpeed(rxBps);
        DrawHelper.DrawSparklineValues(
            canvas, rightX, graphAreaTop, graphAreaBottom,
            "Upload", txText, Colors.NetworkUploadAccent,
            "Download", rxText, Colors.NetworkDownloadAccent);
    }
}
