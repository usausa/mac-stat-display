namespace MacStatDisplay.Settings;

internal sealed record DisplaySettings
{
    public string Monitor { get; init; } = default!;

    public string Driver { get; init; } = default!;

    public int UpdatePeriod { get; init; } = 3;

    public int? RefreshPeriod { get; init; }

    public int JpegQuality { get; init; } = 100;

    public int DeviceRetrySeconds { get; init; } = 5;

    public GridSettings Grid { get; init; } = new();

    public WidgetEntry Header { get; init; } = new() { Type = "TitleBar" };

    public List<WidgetEntry> Widgets { get; init; } = [];

    public IEnumerable<(string Name, int Value)> EnumerateInvalidValues()
    {
        if (UpdatePeriod < 1)
        {
            yield return (nameof(UpdatePeriod), UpdatePeriod);
        }
        if (RefreshPeriod is < 0)
        {
            yield return (nameof(RefreshPeriod), RefreshPeriod.Value);
        }
        if (DeviceRetrySeconds < 1)
        {
            yield return (nameof(DeviceRetrySeconds), DeviceRetrySeconds);
        }
        if (Grid.Columns < 1)
        {
            yield return ($"{nameof(Grid)}:{nameof(Grid.Columns)}", Grid.Columns);
        }
        if (Grid.Rows < 1)
        {
            yield return ($"{nameof(Grid)}:{nameof(Grid.Rows)}", Grid.Rows);
        }
    }
}

internal sealed record GridSettings
{
    public int Columns { get; init; } = 4;

    public int Rows { get; init; } = 4;
}

internal sealed record WidgetEntry
{
    public string Type { get; init; } = default!;

    public int Column { get; init; }

    public int Row { get; init; }

    public int ColumnSpan { get; init; } = 1;

    public int RowSpan { get; init; } = 1;

    // ReSharper disable once CollectionNeverUpdated.Global
    public Dictionary<string, string> Parameters { get; init; } = [];
}
