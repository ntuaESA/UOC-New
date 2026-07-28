namespace NTUA.UOC.Application.Operations;

public interface IUocManagementService
{
    Task<IReadOnlyList<LookupItem>> GetOutageDistrictsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItem>> GetAlarmTypesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItem>> GetPhaseCodesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FeederItem>> GetFeedersAsync(string? search, CancellationToken cancellationToken = default);
    Task<FeederEdit?> GetFeederAsync(int id, CancellationToken cancellationToken = default);
    Task<int> SaveFeederAsync(FeederEdit feeder, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LogbookItem>> GetLogbookAsync(string? search, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default);
    Task<LogbookEdit?> GetLogbookEntryAsync(int id, CancellationToken cancellationToken = default);
    Task<int> SaveLogbookEntryAsync(LogbookEdit entry, string user, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartmentItem>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItem>> GetPhoneDistrictsAsync(CancellationToken cancellationToken = default);
    Task<int> SaveDepartmentAsync(DepartmentEdit department, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StandbyItem>> GetStandbyAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<int> AddStandbyAsync(StandbyEdit standby, string user, CancellationToken cancellationToken = default);

    Task<EmployeeEdit?> GetEmployeeAsync(int employeeId, CancellationToken cancellationToken = default);
    Task SaveEmployeeAsync(EmployeeEdit employee, string user, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EmployeeExportItem>> GetEmployeeExportAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OcrInventoryItem>> GetOcrInventoryAsync(string? search, CancellationToken cancellationToken = default);

    Task<OutageEdit?> GetOutageAsync(int id, CancellationToken cancellationToken = default);
    Task<int> SaveOutageAsync(OutageEdit outage, string user, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutageReportItem>> GetOutageReportAsync(DateTime from, DateTime to, int? districtId, int? feederId = null, string? location = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DistrictOutageTotal>> GetDistrictOutageTotalsAsync(DateTime from, DateTime to, int? districtId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MonthlyOutageTotal>> GetMonthlyOutageTotalsAsync(int year, int? districtId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<int>> GetOutageReportYearsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditItem>> GetAuditAsync(CancellationToken cancellationToken = default);
}

public sealed record LookupItem(int Id, string Code, string Name);

public sealed record FeederItem(int Id, int DistrictCode, string District, string FeederName, string Recloser, string? Comments);

public sealed class FeederEdit
{
    public int Id { get; set; }
    public int DistrictCode { get; set; }
    public string FeederName { get; set; } = string.Empty;
    public string Recloser { get; set; } = string.Empty;
    public string? Comments { get; set; }
}

public static class LogbookUtilities
{
    public static readonly IReadOnlyList<string> All = ["Gas", "Water", "Electric", "Telecommunication", "Safety", "Site Inspection", "EMS", "Email", "Other"];
}

public sealed record LogbookItem(
    int Id,
    string Entry,
    string EmployeeUser,
    DateTime EventDate,
    string? Utility,
    bool RepairNotificationRequired,
    string? RepairNotificationNumber,
    DateTime? RepairNotificationCreatedDate)
{
    public string NotificationStatus => !RepairNotificationRequired
        ? "Not required"
        : string.IsNullOrWhiteSpace(RepairNotificationNumber) ? "Pending" : "Created";
}

public sealed class LogbookEdit
{
    public int Id { get; set; }
    public string Entry { get; set; } = string.Empty;
    public DateTime? EventDate { get; set; } = DateTime.Today;
    public TimeSpan? EventTime { get; set; } = new(DateTime.Now.Hour, DateTime.Now.Minute, 0);
    public string Utility { get; set; } = string.Empty;
    public bool RepairNotificationRequired { get; set; }
    public string? RepairNotificationNumber { get; set; }
    public DateTime? RepairNotificationCreatedDate { get; set; }
}

public sealed record DepartmentItem(int DivisionId, string DivisionCode, string DivisionName, string DistrictCode, string DistrictName);

public sealed class DepartmentEdit
{
    public int DivisionId { get; set; }
    public string DivisionCode { get; set; } = string.Empty;
    public string DivisionName { get; set; } = string.Empty;
    public string DistrictCode { get; set; } = string.Empty;
}

public sealed record StandbyItem(int Id, int? RadioCallNumber, string EmployeeName, DateTime StartDate, DateTime EndDate, bool Active, string? UpdatedBy);

public sealed class StandbyEdit
{
    public int? RadioCallNumber { get; set; }
    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(7);
    public bool Active { get; set; } = true;
}

public sealed class EmployeeEdit
{
    public int EmployeeId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int? RadioCallNumber { get; set; }
    public string? PrimaryPhone { get; set; }
    public string? SecondaryPhone { get; set; }
    public string? OtherPhone { get; set; }
    public bool EmploymentStatus { get; set; } = true;
    public string? District { get; set; }
    public string? Department { get; set; }
    public string? Title { get; set; }
    public bool ManagerStatus { get; set; }
    public int? ManagedBy { get; set; }
}

public sealed record EmployeeExportItem(int EmployeeId, string FirstName, string LastName, int? RadioCallNumber, string? PrimaryPhone, string? SecondaryPhone, string? OtherPhone, bool EmploymentStatus, string? District, string? Department, string? Title);

public sealed record OcrInventoryItem(int EquipmentId, string EquipmentNumber, string SerialNumber, string Manufacturer, string Type, string PhaseAssignment, string Version, int ContinuousCurrent, int TripCurrent, int MaxInterruptCurrent, int KvBil, string LocationName, string StationNumber, string LineNumber, string PoleNumber);

public sealed class OutageEdit
{
    public int Id { get; set; }
    public int DistrictCode { get; set; }
    public DateTime EventDateTime { get; set; } = DateTime.Today;
    public int SubStation { get; set; }
    public string? Comment { get; set; }
    public int AlarmType { get; set; }
    public int? PhaseTarget { get; set; }
    public TimeSpan? StartTime { get; set; } = new(DateTime.Now.Hour, DateTime.Now.Minute, 0);
    public string? WeatherCondition { get; set; }
    public string? CauseOfOutage { get; set; }
    public string? Location { get; set; }
    public string? FuseSize { get; set; }
    public bool LocationAssociated { get; set; }
}

public sealed record OutageReportItem(
    int Id,
    DateTime EventDateTime,
    TimeSpan? StartTime,
    string District,
    string Feeder,
    string AlarmType,
    string? PhaseCode,
    bool LocationAssociated,
    string? Location,
    string? FuseSize,
    string? Cause,
    string? WeatherCondition,
    string? EmployeeUser,
    string? Comment)
{
    public DateTime IncidentDateTime => EventDateTime.Date.Add(StartTime ?? EventDateTime.TimeOfDay);
}

public sealed record DistrictOutageTotal(int FeederId, string Feeder, int Operations);

public sealed record MonthlyOutageTotal(
    int FeederId,
    string Feeder,
    int Jan,
    int Feb,
    int Mar,
    int Apr,
    int May,
    int Jun,
    int Jul,
    int Aug,
    int Sep,
    int Oct,
    int Nov,
    int Dec,
    int Total)
{
    public IReadOnlyList<int> Months => [Jan, Feb, Mar, Apr, May, Jun, Jul, Aug, Sep, Oct, Nov, Dec];
}

public sealed record AuditItem(int Id, int EmployeeId, string Details, string? UpdatedBy, DateTime LastUpdated);
