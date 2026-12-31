namespace MacStatDisplay.Display;

using SkiaSharp;

internal sealed class FileDisplayDriver(int quality) : IDisplayDriver
{
    public int Width => 1280;

    public int Height => 480;

    public int RefreshIntervalSeconds => 0;

    public void Dispose()
    {
    }

    public DisplayStatus Initialize() => DisplayStatus.Ready;

    public void Draw(SKSurface surface)
    {
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, quality);

        var filePath = Path.Combine(AppContext.BaseDirectory, "display.jpg");
        using var stream = File.Create(filePath);
        data.SaveTo(stream);
    }

    public void Refresh()
    {
    }
}
