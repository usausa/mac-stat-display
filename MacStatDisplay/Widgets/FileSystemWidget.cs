namespace MacStatDisplay.Widgets;

using MacStatDisplay.Monitor;
using MacStatDisplay.Theme;

using SkiaSharp;

internal sealed class FileSystemWidget : IWidget
{
    public void Initialize(IReadOnlyDictionary<string, string> parameters)
    {
    }

    public void Draw(SKCanvas canvas, SKRect rect, ISystemMonitor monitor)
    {
        DrawHelper.DrawPanel(canvas, rect);
        DrawHelper.DrawTitle(canvas, rect, "Disk Usage");

        var entries = monitor.FileSystems;
        if (entries.Count == 0)
        {
            return;
        }

        // Calculate
        var contentTop = rect.Top + Layout.TitleOffsetY + Layout.ContentTopGap;
        var contentBottom = rect.Bottom - Layout.PaddingY;
        var contentH = contentBottom - contentTop;

        var count = Math.Clamp((int)(contentH / Layout.BarEntryMinHeight), 1, entries.Count);
        DrawHelper.DrawRemainingCount(canvas, rect, entries.Count - count);

        var entryH = contentH / count;
        for (var i = 0; i < count; i++)
        {
            var e = entries[i];
            var totalGb = e.TotalSize / (1024.0 * 1024.0 * 1024.0);
            var freeGb = e.FreeSize / (1024.0 * 1024.0 * 1024.0);
            var usage = e.TotalSize > 0 ? (double)(e.TotalSize - e.FreeSize) / e.TotalSize * 100.0 : 0;
            DrawEntry(canvas, rect, e.MountPoint, totalGb, freeGb, usage, contentTop + (i * entryH), entryH);
        }
    }

    private static void DrawEntry(
        SKCanvas canvas, SKRect rect,
        string mount, double totalGb, double freeGb, double usage,
        float entryTop, float entryH)
    {
        var leftX = rect.Left + Layout.PaddingX;
        var rightX = rect.Right - Layout.PaddingX;
        var usedGb = totalGb - freeGb;
        var centerY = entryTop + (entryH / 2f);

        // Bar
        var barTop = centerY + Layout.BarGaugeMargin;
        var barBottom = Math.Min(barTop + Layout.BarHeight, entryTop + entryH - Layout.BarGaugeMargin);
        var barRect = new SKRect(leftX, barTop, rightX, barBottom);

        canvas.DrawRoundRect(barRect, Layout.BarRadius, Layout.BarRadius, DrawHelper.GetFillPaint(Colors.TrackColor));

        var fillWidth = barRect.Width * (float)Math.Clamp(usage, 0, 100) / 100f;
        var fillRect = new SKRect(barRect.Left, barRect.Top, barRect.Left + fillWidth, barRect.Bottom);
        canvas.DrawRoundRect(fillRect, Layout.BarRadius, Layout.BarRadius, DrawHelper.GetFillPaint(Colors.FileSystemAccent));

        // Left
        var mountFont = DrawHelper.GetFont(FontSize.SubLabel);
        canvas.DrawText(mount, leftX, centerY + mountFont.Metrics.Ascent - mountFont.Metrics.Descent, SKTextAlign.Left, mountFont, DrawHelper.GetFillPaint(Colors.TextSecondary));

        var gbText = $"{usedGb:0.0} / {totalGb:0.0} GB";
        canvas.DrawText(gbText, leftX, centerY, SKTextAlign.Left, mountFont, DrawHelper.GetFillPaint(Colors.FileSystemAccent));

        // Right
        var pctFont = DrawHelper.GetFont(FontSize.PrimaryValue, true);
        var pctText = $"{usage:0}%";
        canvas.DrawText(pctText, rightX - pctFont.MeasureText(pctText), centerY, SKTextAlign.Left, pctFont, DrawHelper.GetFillPaint(Colors.FileSystemAccent));
    }
}
