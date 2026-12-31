namespace MacStatDisplay.Display;

using SkiaSharp;

internal enum DisplayStatus
{
    Ready = 0,
    DeviceNotFound,
    HandshakeFailed
}

internal interface IDisplayDriver : IDisposable
{
    int Width { get; }

    int Height { get; }

    int RefreshIntervalSeconds { get; }

    DisplayStatus Initialize();

    void Draw(SKSurface surface);

    void Refresh();
}
