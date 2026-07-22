namespace NTUA.UOC.Application.Models;

public sealed class UocAppInfo
{
    public string Environment { get; init; } = "Development";
    public string Version { get; init; } = "0.1.1";
    public string ReleaseName { get; init; } = "Logbook changes and UI modifications";
}

