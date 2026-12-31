namespace MacStatDisplay.Widgets;

using MacStatDisplay.Monitor;
using MacStatDisplay.Theme;

using SkiaSharp;

internal sealed class CpuClockWidget : IWidget
{
    private float subValueColumnWidth;

    public void Initialize(IReadOnlyDictionary<string, string> parameters)
    {
        subValueColumnWidth = DrawHelper.MeasureSubValueWidth("000000");
    }

    public void Draw(SKCanvas canvas, SKRect rect, ISystemMonitor monitor)
    {
        DrawHelper.DrawPanel(canvas, rect);
        DrawHelper.DrawTitle(canvas, rect, "CPU Clock");

        // Main value
        DrawHelper.DrawValue(canvas, FormatMegahertz(monitor.CpuFrequencyAllHz, " MHz"), rect.Right - Layout.PaddingX, rect.Bottom - Layout.PaddingY, Colors.CpuClockAccent);

        // E-Core / P-Core
        var leftX = rect.Left + Layout.PaddingX;
        var y = rect.Bottom - Layout.PaddingY;
        DrawHelper.DrawStackedValue(canvas, "E-Core", FormatMegahertz(monitor.CpuFrequencyEfficiencyHz), leftX, y, Colors.CpuClockAccent);
        DrawHelper.DrawStackedValue(canvas, "P-Core", FormatMegahertz(monitor.CpuFrequencyPerformanceHz), leftX + subValueColumnWidth, y, Colors.CpuClockAccent);
    }

    private static string FormatMegahertz(double? value, string unit = "") => value.HasValue ? $"{value.Value / 1_000_000.0:0}{unit}" : "-";
}
