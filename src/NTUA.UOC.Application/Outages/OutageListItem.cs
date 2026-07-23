namespace NTUA.UOC.Application.Outages;

public sealed record OutageListItem(
    int Id,
    DateTime EventDateTime,
    TimeSpan? StartTime,
    string? District,
    string? Feeder,
    string? Location,
    string? Cause,
    string? WeatherCondition,
    string? Comment)
{
    public DateTime IncidentDateTime => EventDateTime.Date.Add(StartTime ?? EventDateTime.TimeOfDay);
}

