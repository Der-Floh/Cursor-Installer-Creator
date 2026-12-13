using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace Cursor_Installer_Creator.Data;

public sealed partial class InfFile : ObservableObject
{
    [ObservableProperty]
    public partial string? SchemeName { get; set; }

    [ObservableProperty]
    public partial string? Provider { get; set; }

    [ObservableProperty]
    public partial InfSignature Signature { get; set; }

    [ObservableProperty]
    public partial Version? DriverVer { get; set; }

    [ObservableProperty]
    public partial InstallScope Scope { get; set; }

    public AppEntry AppEntry { get; init; } = new();

    public ObservableCollection<InfCursorEntry> Cursors { get; } = [];

    /// <summary>
    /// Entries that were present in the parsed INF but could not be mapped to a cursor slot,
    /// either because the name is unknown or because the slot was already taken.
    /// </summary>
    public List<string> SkippedEntries { get; } = [];

    public InfFile CloneMetadata() => new()
    {
        SchemeName = SchemeName,
        Provider = Provider,
        Signature = Signature,
        DriverVer = DriverVer,
        Scope = Scope,
        AppEntry = AppEntry.Clone(),
    };

    public InfFile WithProvider(string provider)
    {
        var copy = CloneMetadata();
        copy.Provider = provider;
        foreach (var entry in Cursors)
            copy.Cursors.Add(entry);

        return copy;
    }

    public override string ToString()
        => $"{SchemeName ?? "Unknown Scheme"} by {Provider ?? "Unknown Provider"}";
}

public sealed partial class InfCursorEntry : ObservableObject
{
    [ObservableProperty]
    public partial ICursor? Cursor { get; set; }

    [ObservableProperty]
    public partial CursorAssignment? Assignment { get; set; }

    [ObservableProperty]
    public partial string? SourcePath { get; set; }

    [ObservableProperty]
    public partial bool IsCustom { get; set; }

    public override string ToString()
        => $"{Assignment?.ToString() ?? "Unknown"} ({Cursor?.Type})";
}
