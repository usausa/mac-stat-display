namespace MacStatDisplay.Widgets;

using MacStatDisplay.Helpers;
using MacStatDisplay.Monitor;
using MacStatDisplay.Theme;

using SkiaSharp;

internal sealed class DiskIoWidget : IWidget
{
    private readonly Dictionary<string, RingBuffer> readHistory = [];
    private readonly Dictionary<string, RingBuffer> writeHistory = [];

    public void Initialize(IReadOnlyDictionary<string, string> parameters)
    {
    }

    public void Draw(SKCanvas canvas, SKRect rect, ISystemMonitor monitor)
    {
        DrawHelper.DrawPanel(canvas, rect);
        DrawHelper.DrawTitle(canvas, rect, "Disk I/O");

        var entries = monitor.DiskDevices;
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

        var count = Math.Clamp((int)(contentH / Layout.SparklineEntryMinHeight), 1, entries.Count);
        DrawHelper.DrawRemainingCount(canvas, rect, entries.Count - count);

        var entryH = contentH / count;
        for (var i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var readBuffer = readHistory.GetOrAdd(e.Name, () => new RingBuffer(Layout.SparklineCapacity));
            var writeBuffer = writeHistory.GetOrAdd(e.Name, () => new RingBuffer(Layout.SparklineCapacity));
            readBuffer.Push((float)e.ReadBytesPerSec);
            writeBuffer.Push((float)e.WriteBytesPerSec);
            if (i < count)
            {
                DrawIoEntry(
                    canvas, e.Name, e.ReadBytesPerSec, e.WriteBytesPerSec,
                    leftX, rightX, contentTop + (i * entryH), entryH,
                    readBuffer, writeBuffer);
            }
        }

        if (readHistory.Count > entries.Count)
        {
            readHistory.RemoveWhere(x => entries.All(e => e.Name != x));
            writeHistory.RemoveWhere(x => entries.All(e => e.Name != x));
        }
    }

    private static void DrawIoEntry(
        SKCanvas canvas, string name, double readBps, double writeBps,
        float leftX, float rightX, float entryTop, float entryH,
        RingBuffer rHist, RingBuffer wHist)
    {
        // Name
        var nameFont = DrawHelper.GetFont(FontSize.SubLabel);
        canvas.DrawText(name, leftX, entryTop + Layout.SparklineEntryNameBaseline, SKTextAlign.Left, nameFont, DrawHelper.GetFillPaint(Colors.TextSecondary));

        // Calculate
        var graphAreaTop = entryTop + Layout.SparklineLabelHeight;
        var graphAreaBottom = entryTop + entryH - Layout.SparklineGraphMargin;
        var centerY = graphAreaTop + ((graphAreaBottom - graphAreaTop) / 2f);
        var graphRight = rightX - Layout.SparklineValueColumnWidth;

        var sharedMax = Math.Max(Math.Max(wHist.Max(), rHist.Max()), 1f);

        // Upper
        var wGraphRect = new SKRect(leftX, graphAreaTop, graphRight - Layout.SparklineGraphGap, centerY - Layout.SparklineCenterGap);
        DrawHelper.DrawSparkline(canvas, wGraphRect, wHist, sharedMax, Colors.DiskWriteAccent);

        // Lower
        var rGraphRect = new SKRect(leftX, centerY + Layout.SparklineCenterGap, graphRight - Layout.SparklineGraphGap, graphAreaBottom);
        DrawHelper.DrawSparklineInverted(canvas, rGraphRect, rHist, sharedMax, Colors.DiskReadAccent);

        // Side
        var wText = DrawHelper.FormatSpeed(writeBps);
        var rText = DrawHelper.FormatSpeed(readBps);
        DrawHelper.DrawSparklineValues(
            canvas, rightX, graphAreaTop, graphAreaBottom,
            "Write", wText, Colors.DiskWriteAccent,
            "Read", rText, Colors.DiskReadAccent);
    }
}
