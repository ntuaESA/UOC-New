namespace NTUA.UOC.Application.Outages;

public sealed record OutageListItem(
    int Id,
    DateTime EventDateTime,
    string? District,
    string? Feeder,
    string? Location,
    string? Cause,
    string? WeatherCondition,
    string? Comment);

