using Dapper;
using NTUA.UOC.Application.Operations;
using NTUA.UOC.Infrastructure.Data;

namespace NTUA.UOC.Infrastructure.Operations;

internal sealed class SqlUocManagementService(SqlConnectionFactory connections) : IUocManagementService
{
    public async Task<IReadOnlyList<LookupItem>> GetOutageDistrictsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT ID, DistrictCode AS Code, DistrictName AS Name FROM dbo.Districts ORDER BY DistrictName;";
        await using var connection = connections.CreateMomentaryOutage();
        return (await connection.QueryAsync<LookupItem>(new CommandDefinition(sql, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<LookupItem>> GetAlarmTypesAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT ID, CONVERT(varchar(20), ID) AS Code, AlarmType AS Name FROM dbo.AlarmType ORDER BY AlarmType;";
        await using var connection = connections.CreateMomentaryOutage();
        return (await connection.QueryAsync<LookupItem>(new CommandDefinition(sql, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<LookupItem>> GetPhaseCodesAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT ID, CONVERT(varchar(20), ID) AS Code, PhaseCode AS Name FROM dbo.PhaseCodes ORDER BY PhaseCode;";
        await using var connection = connections.CreateMomentaryOutage();
        return (await connection.QueryAsync<LookupItem>(new CommandDefinition(sql, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<FeederItem>> GetFeedersAsync(string? search, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DECLARE @Pattern nvarchar(260) = '%' + @Search + '%';
            SELECT feeder.ID, district.DistrictName AS District, feeder.FeederName, feeder.Recloser, feeder.Comments
            FROM dbo.Feeders feeder
            JOIN dbo.Districts district ON district.ID = feeder.DistrictCode
            WHERE @Search = '' OR district.DistrictName LIKE @Pattern OR feeder.FeederName LIKE @Pattern OR feeder.Recloser LIKE @Pattern
            ORDER BY district.DistrictName, feeder.FeederName;
            """;
        await using var connection = connections.CreateMomentaryOutage();
        return (await connection.QueryAsync<FeederItem>(new CommandDefinition(sql, new { Search = (search ?? string.Empty).Trim() }, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<FeederEdit?> GetFeederAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT ID, DistrictCode, FeederName, Recloser, Comments FROM dbo.Feeders WHERE ID = @Id;";
        await using var connection = connections.CreateMomentaryOutage();
        return await connection.QuerySingleOrDefaultAsync<FeederEdit>(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<int> SaveFeederAsync(FeederEdit feeder, CancellationToken cancellationToken = default)
    {
        const string insert = "INSERT dbo.Feeders (DistrictCode, FeederName, Recloser, Comments) OUTPUT INSERTED.ID VALUES (@DistrictCode, @FeederName, @Recloser, @Comments);";
        const string update = "UPDATE dbo.Feeders SET DistrictCode=@DistrictCode, FeederName=@FeederName, Recloser=@Recloser, Comments=@Comments WHERE ID=@Id; SELECT @Id;";
        await using var connection = connections.CreateMomentaryOutage();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(feeder.Id == 0 ? insert : update, feeder, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<LogbookItem>> GetLogbookAsync(string? search, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DECLARE @Pattern nvarchar(260) = '%' + @Search + '%';
            SELECT TOP (500) ID, LogBook AS Entry, EmployeeUser, EventDate
            FROM dbo.Logbook
            WHERE @Search = '' OR LogBook LIKE @Pattern OR EmployeeUser LIKE @Pattern
            ORDER BY EventDate DESC, ID DESC;
            """;
        await using var connection = connections.CreateUoc();
        return (await connection.QueryAsync<LogbookItem>(new CommandDefinition(sql, new { Search = (search ?? string.Empty).Trim() }, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<int> AddLogbookEntryAsync(string entry, string user, CancellationToken cancellationToken = default)
    {
        const string sql = "INSERT dbo.Logbook (LogBook, EmployeeUser, EventDate) OUTPUT INSERTED.ID VALUES (@Entry, @User, GETDATE());";
        await using var connection = connections.CreateUoc();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(sql, new { Entry = entry.Trim(), User = user }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<DepartmentItem>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT division.DivisionID, RTRIM(division.DivisionCode) AS DivisionCode, division.DivisionName,
                   RTRIM(division.DistrictCode) AS DistrictCode, district.DistrictName
            FROM dbo.NTUA_EmployeePhoneNumber_Division division
            LEFT JOIN dbo.NTUA_EmployeePhoneNumber_District district ON district.DistrictCode = division.DistrictCode
            ORDER BY district.DistrictName, division.DivisionName;
            """;
        await using var connection = connections.CreateUoc();
        return (await connection.QueryAsync<DepartmentItem>(new CommandDefinition(sql, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<LookupItem>> GetPhoneDistrictsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT ROW_NUMBER() OVER (ORDER BY DistrictName) AS Id, RTRIM(DistrictCode) AS Code, DistrictName AS Name FROM dbo.NTUA_EmployeePhoneNumber_District ORDER BY DistrictName;";
        await using var connection = connections.CreateUoc();
        return (await connection.QueryAsync<LookupItem>(new CommandDefinition(sql, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<int> SaveDepartmentAsync(DepartmentEdit department, CancellationToken cancellationToken = default)
    {
        const string insert = "INSERT dbo.NTUA_EmployeePhoneNumber_Division (DivisionCode, DivisionName, DistrictCode) OUTPUT INSERTED.DivisionID VALUES (@DivisionCode, @DivisionName, @DistrictCode);";
        const string update = "UPDATE dbo.NTUA_EmployeePhoneNumber_Division SET DivisionCode=@DivisionCode, DivisionName=@DivisionName, DistrictCode=@DistrictCode WHERE DivisionID=@DivisionId; SELECT @DivisionId;";
        await using var connection = connections.CreateUoc();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(department.DivisionId == 0 ? insert : update, department, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<StandbyItem>> GetStandbyAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT standby.id AS Id, standby.RadioCallNumber,
                   COALESCE(employee.FirstName + ' ' + employee.LastName, 'Unassigned') AS EmployeeName,
                   standby.StartDate, standby.EndDate, standby.Active, standby.UpdatedBy
            FROM dbo.NTUA_EmployeePhoneNumber_Standby standby
            LEFT JOIN dbo.NTUA_EmployeePhoneNumber employee ON employee.RadioCallNumber = standby.RadioCallNumber
            WHERE standby.EndDate >= @From AND standby.StartDate <= @To
            ORDER BY standby.StartDate DESC, standby.id DESC;
            """;
        await using var connection = connections.CreateUoc();
        return (await connection.QueryAsync<StandbyItem>(new CommandDefinition(sql, new { From = from.Date, To = to.Date }, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<int> AddStandbyAsync(StandbyEdit standby, string user, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT dbo.NTUA_EmployeePhoneNumber_Standby (RadioCallNumber, StartDate, EndDate, Active, UpdatedBy, LastUpdateTimestamp)
            OUTPUT INSERTED.id VALUES (@RadioCallNumber, @StartDate, @EndDate, @Active, @User, GETDATE());
            """;
        await using var connection = connections.CreateUoc();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(sql, new { standby.RadioCallNumber, standby.StartDate, standby.EndDate, standby.Active, User = user }, cancellationToken: cancellationToken));
    }

    public async Task<EmployeeEdit?> GetEmployeeAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT EmployeeID AS EmployeeId, FirstName, LastName, RadioCallNumber, Phone_Primary AS PrimaryPhone,
                   Phone_Secondary AS SecondaryPhone, Phone_Other AS OtherPhone, EmploymentStatus, District,
                   Department, Title, ManagerStatus, ManageBy AS ManagedBy
            FROM dbo.NTUA_EmployeePhoneNumber WHERE EmployeeID=@EmployeeId;
            """;
        await using var connection = connections.CreateUoc();
        return await connection.QuerySingleOrDefaultAsync<EmployeeEdit>(new CommandDefinition(sql, new { EmployeeId = employeeId }, cancellationToken: cancellationToken));
    }

    public async Task SaveEmployeeAsync(EmployeeEdit employee, string user, CancellationToken cancellationToken = default)
    {
        const string existsSql = "SELECT COUNT(1) FROM dbo.NTUA_EmployeePhoneNumber WHERE EmployeeID=@EmployeeId;";
        const string insert = """
            INSERT dbo.NTUA_EmployeePhoneNumber (EmployeeID, FirstName, LastName, RadioCallNumber, Phone_Primary, Phone_Secondary, Phone_Other, EmploymentStatus, District, Department, Title, ManagerStatus, ManageBy)
            VALUES (@EmployeeId, @FirstName, @LastName, @RadioCallNumber, @PrimaryPhone, @SecondaryPhone, @OtherPhone, @EmploymentStatus, @District, @Department, @Title, @ManagerStatus, @ManagedBy);
            """;
        const string update = """
            UPDATE dbo.NTUA_EmployeePhoneNumber SET FirstName=@FirstName, LastName=@LastName, RadioCallNumber=@RadioCallNumber,
              Phone_Primary=@PrimaryPhone, Phone_Secondary=@SecondaryPhone, Phone_Other=@OtherPhone, EmploymentStatus=@EmploymentStatus,
              District=@District, Department=@Department, Title=@Title, ManagerStatus=@ManagerStatus, ManageBy=@ManagedBy
            WHERE EmployeeID=@EmployeeId;
            """;
        const string audit = "INSERT dbo.NTUA_EmployeePhoneNumber_Log (EmployeeID, Details, UpdatedBy, LastUpdateTimestamp) VALUES (@EmployeeId, @Details, @User, GETDATE());";

        await using var connection = connections.CreateUoc();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var exists = await connection.ExecuteScalarAsync<int>(new CommandDefinition(existsSql, new { employee.EmployeeId }, transaction, cancellationToken: cancellationToken));
        await connection.ExecuteAsync(new CommandDefinition(exists == 0 ? insert : update, employee, transaction, cancellationToken: cancellationToken));
        await connection.ExecuteAsync(new CommandDefinition(audit, new { employee.EmployeeId, Details = exists == 0 ? "Employee added" : "Employee updated", User = user }, transaction, cancellationToken: cancellationToken));
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EmployeeExportItem>> GetEmployeeExportAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT EmployeeID AS EmployeeId, FirstName, LastName, RadioCallNumber, Phone_Primary AS PrimaryPhone,
                   Phone_Secondary AS SecondaryPhone, Phone_Other AS OtherPhone, EmploymentStatus, District, Department, Title
            FROM dbo.NTUA_EmployeePhoneNumber ORDER BY EmploymentStatus DESC, RadioCallNumber, LastName, FirstName;
            """;
        await using var connection = connections.CreateUoc();
        return (await connection.QueryAsync<EmployeeExportItem>(new CommandDefinition(sql, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<OcrInventoryItem>> GetOcrInventoryAsync(string? search, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DECLARE @Pattern nvarchar(260) = '%' + @Search + '%';
            SELECT equipment.EquipmentID, equipment.EquipmentNum AS EquipmentNumber, equipment.SerialNumber,
                   equipment.Manu AS Manufacturer, equipment.Type, equipment.PhaseAssignment, equipment.Version,
                   equipment.ContCurrent AS ContinuousCurrent, equipment.TripCurrent, equipment.MaxIntCurrent AS MaxInterruptCurrent,
                   equipment.kvBil AS KvBil, location.LocationName, location.StationNum AS StationNumber,
                   location.LineNum AS LineNumber, location.PoleNum AS PoleNumber
            FROM dbo.OCREquipment equipment
            JOIN dbo.OCRLocation location ON location.LocationID = equipment.LocationID
            WHERE @Search = '' OR equipment.EquipmentNum LIKE @Pattern OR equipment.SerialNumber LIKE @Pattern
               OR equipment.Manu LIKE @Pattern OR location.LocationName LIKE @Pattern OR location.StationNum LIKE @Pattern
            ORDER BY location.LocationName, equipment.EquipmentNum;
            """;
        await using var connection = connections.CreateUoc();
        return (await connection.QueryAsync<OcrInventoryItem>(new CommandDefinition(sql, new { Search = (search ?? string.Empty).Trim() }, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<OutageEdit?> GetOutageAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT ID, DistrictCode, EventDateTime, SubStation, Comment, AlarmType, PhaseTarget, StartTime,
                   WeatherCondition, CauseofOutage AS CauseOfOutage, Location, LocationAssociate AS LocationAssociated
            FROM dbo.MomentaryOutage WHERE ID=@Id;
            """;
        await using var connection = connections.CreateMomentaryOutage();
        return await connection.QuerySingleOrDefaultAsync<OutageEdit>(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<int> SaveOutageAsync(OutageEdit outage, CancellationToken cancellationToken = default)
    {
        const string insert = """
            INSERT dbo.MomentaryOutage (DistrictCode, EventDateTime, SubStation, Comment, AlarmType, PhaseTarget, StartTime, WeatherCondition, CauseofOutage, Location, LocationAssociate)
            OUTPUT INSERTED.ID VALUES (@DistrictCode, @EventDateTime, @SubStation, @Comment, @AlarmType, @PhaseTarget, @StartTime, @WeatherCondition, @CauseOfOutage, @Location, @LocationAssociated);
            """;
        const string update = """
            UPDATE dbo.MomentaryOutage SET DistrictCode=@DistrictCode, EventDateTime=@EventDateTime, SubStation=@SubStation,
              Comment=@Comment, AlarmType=@AlarmType, PhaseTarget=@PhaseTarget, StartTime=@StartTime, WeatherCondition=@WeatherCondition,
              CauseofOutage=@CauseOfOutage, Location=@Location, LocationAssociate=@LocationAssociated WHERE ID=@Id; SELECT @Id;
            """;
        await using var connection = connections.CreateMomentaryOutage();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(outage.Id == 0 ? insert : update, outage, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OutageReportItem>> GetOutageReportAsync(DateTime from, DateTime to, int? districtId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT outage.ID, outage.EventDateTime, district.DistrictName AS District, feeder.FeederName AS Feeder,
                   alarm.AlarmType, phase.PhaseCode, outage.Location, outage.CauseofOutage AS Cause,
                   outage.WeatherCondition, outage.Comment
            FROM dbo.MomentaryOutage outage
            JOIN dbo.Districts district ON district.ID=outage.DistrictCode
            JOIN dbo.Feeders feeder ON feeder.ID=outage.SubStation
            JOIN dbo.AlarmType alarm ON alarm.ID=outage.AlarmType
            LEFT JOIN dbo.PhaseCodes phase ON phase.ID=outage.PhaseTarget
            WHERE outage.EventDateTime >= @From AND outage.EventDateTime < DATEADD(day, 1, @To)
              AND (@DistrictId IS NULL OR outage.DistrictCode=@DistrictId)
            ORDER BY outage.EventDateTime DESC, outage.ID DESC;
            """;
        await using var connection = connections.CreateMomentaryOutage();
        return (await connection.QueryAsync<OutageReportItem>(new CommandDefinition(sql, new { From = from.Date, To = to.Date, DistrictId = districtId }, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<AuditItem>> GetAuditAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT TOP (500) id AS Id, EmployeeID, Details, UpdatedBy, LastUpdateTimestamp AS LastUpdated
            FROM dbo.NTUA_EmployeePhoneNumber_Log ORDER BY LastUpdateTimestamp DESC, id DESC;
            """;
        await using var connection = connections.CreateUoc();
        return (await connection.QueryAsync<AuditItem>(new CommandDefinition(sql, cancellationToken: cancellationToken))).AsList();
    }
}
