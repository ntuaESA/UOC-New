namespace NTUA.UOC.Application.Outages;

public sealed record OutageListItem(
    int Id,
    DateTime EventDateTime,
    TimeSpan? StartTime,
    string? District,
    string? Feeder,
    string? Location,
    string? FuseSize,
    string? Cause,
    string? WeatherCondition,
    string? EmployeeUser,
    string? Comment)
{
    public DateTime IncidentDateTime => EventDateTime.Date.Add(StartTime ?? EventDateTime.TimeOfDay);
}

