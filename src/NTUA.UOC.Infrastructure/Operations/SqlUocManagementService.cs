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
            SELECT feeder.ID, feeder.DistrictCode, district.DistrictName AS District, feeder.FeederName, feeder.Recloser, feeder.Comments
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

    public async Task<IReadOnlyList<LogbookItem>> GetLogbookAsync(string? search, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default)
    {
        const string sql = """
            DECLARE @Pattern nvarchar(260) = '%' + @Search + '%';
            DECLARE @Start datetime2 = @StartDate;
            DECLARE @EndExclusive datetime2 = @EndDateExclusive;
            IF COL_LENGTH(N'dbo.Logbook', N'Utility') IS NULL
                OR COL_LENGTH(N'dbo.Logbook', N'RepairNotificationRequired') IS NULL
                OR COL_LENGTH(N'dbo.Logbook', N'RepairNotificationNumber') IS NULL
                OR COL_LENGTH(N'dbo.Logbook', N'RepairNotificationCreatedDate') IS NULL
            BEGIN
                SELECT TOP (500) ID, LogBook AS Entry, EmployeeUser, EventDate,
                       CAST(NULL AS nvarchar(30)) AS Utility, CAST(0 AS bit) AS RepairNotificationRequired,
                       CAST(NULL AS nvarchar(100)) AS RepairNotificationNumber,
                       CAST(NULL AS datetime2) AS RepairNotificationCreatedDate
                FROM dbo.Logbook
                WHERE (@Start IS NULL OR EventDate >= @Start)
                  AND (@EndExclusive IS NULL OR EventDate < @EndExclusive)
                  AND (@Search = '' OR LogBook LIKE @Pattern OR EmployeeUser LIKE @Pattern)
                ORDER BY EventDate DESC, ID DESC;
            END
            ELSE
            BEGIN
                SELECT TOP (500) ID, LogBook AS Entry, EmployeeUser, EventDate, Utility,
                       RepairNotificationRequired, RepairNotificationNumber, RepairNotificationCreatedDate
                FROM dbo.Logbook
                WHERE (@Start IS NULL OR EventDate >= @Start)
                  AND (@EndExclusive IS NULL OR EventDate < @EndExclusive)
                  AND (
                      @Search = '' OR LogBook LIKE @Pattern OR EmployeeUser LIKE @Pattern
                      OR Utility LIKE @Pattern OR RepairNotificationNumber LIKE @Pattern
                  )
                ORDER BY EventDate DESC, ID DESC;
            END
            """;
        var normalizedStartDate = startDate?.Date;
        var normalizedEndDate = (endDate ?? startDate)?.Date;
        await using var connection = connections.CreateUoc();
        return (await connection.QueryAsync<LogbookItem>(new CommandDefinition(sql, new
        {
            Search = (search ?? string.Empty).Trim(),
            StartDate = normalizedStartDate,
            EndDateExclusive = normalizedEndDate?.AddDays(1)
        }, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<LogbookEdit?> GetLogbookEntryAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            IF COL_LENGTH(N'dbo.Logbook', N'Utility') IS NULL
                OR COL_LENGTH(N'dbo.Logbook', N'RepairNotificationRequired') IS NULL
                OR COL_LENGTH(N'dbo.Logbook', N'RepairNotificationNumber') IS NULL
                OR COL_LENGTH(N'dbo.Logbook', N'RepairNotificationCreatedDate') IS NULL
                SELECT ID, LogBook AS Entry, CONVERT(date, EventDate) AS EventDate,
                       CONVERT(time, EventDate) AS EventTime, CAST(NULL AS nvarchar(30)) AS Utility,
                       CAST(0 AS bit) AS RepairNotificationRequired, CAST(NULL AS nvarchar(100)) AS RepairNotificationNumber,
                       CAST(NULL AS datetime2) AS RepairNotificationCreatedDate
                FROM dbo.Logbook WHERE ID=@Id;
            ELSE
                SELECT ID, LogBook AS Entry, CONVERT(date, EventDate) AS EventDate,
                       CONVERT(time, EventDate) AS EventTime, Utility, RepairNotificationRequired,
                       RepairNotificationNumber, RepairNotificationCreatedDate
                FROM dbo.Logbook WHERE ID=@Id;
            """;
        await using var connection = connections.CreateUoc();
        return await connection.QuerySingleOrDefaultAsync<LogbookEdit>(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<int> SaveLogbookEntryAsync(LogbookEdit entry, string user, CancellationToken cancellationToken = default)
    {
        const string migrationCheck = """
            SELECT CASE
                WHEN COL_LENGTH(N'dbo.Logbook', N'Utility') IS NULL
                    OR COL_LENGTH(N'dbo.Logbook', N'RepairNotificationRequired') IS NULL
                    OR COL_LENGTH(N'dbo.Logbook', N'RepairNotificationNumber') IS NULL
                    OR COL_LENGTH(N'dbo.Logbook', N'RepairNotificationCreatedDate') IS NULL
                THEN 0
                ELSE 1
            END;
            """;
        const string insert = """
            INSERT dbo.Logbook (LogBook, EmployeeUser, EventDate, Utility, RepairNotificationRequired,
                RepairNotificationNumber, RepairNotificationCreatedDate)
            OUTPUT INSERTED.ID VALUES (@Entry, @User, @CombinedEventDate, @Utility,
                @RepairNotificationRequired, @RepairNotificationNumber, @RepairNotificationCreatedDate);
            """;
        const string update = """
            UPDATE dbo.Logbook SET LogBook=@Entry, EmployeeUser=@User, EventDate=@CombinedEventDate,
                Utility=@Utility, RepairNotificationRequired=@RepairNotificationRequired,
                RepairNotificationNumber=@RepairNotificationNumber,
                RepairNotificationCreatedDate=@RepairNotificationCreatedDate
            WHERE ID=@Id;
            """;

        if (entry.EventDate is not { } eventDate || entry.EventTime is not { } eventTime)
            throw new ArgumentException("Event date and event time are required.", nameof(entry));

        var combinedEventDate = eventDate.Date.Add(eventTime);
        var notificationNumber = string.IsNullOrWhiteSpace(entry.RepairNotificationNumber) ? null : entry.RepairNotificationNumber.Trim();
        DateTime? notificationCreatedDate = notificationNumber is null ? null : entry.RepairNotificationCreatedDate ?? DateTime.Now;

        await using var connection = connections.CreateUoc();
        await connection.OpenAsync(cancellationToken);
        if (await connection.ExecuteScalarAsync<int>(new CommandDefinition(migrationCheck, cancellationToken: cancellationToken)) == 0)
            throw new InvalidOperationException("The Logbook database enhancement has not been installed. Run database/001_logbook_enhancements.sql first.");

        var id = entry.Id;
        var values = new
        {
            entry.Id,
            Entry = entry.Entry.Trim(),
            User = user,
            CombinedEventDate = combinedEventDate,
            Utility = entry.Utility,
            entry.RepairNotificationRequired,
            RepairNotificationNumber = notificationNumber,
            RepairNotificationCreatedDate = notificationCreatedDate
        };
        if (id == 0)
            id = await connection.QuerySingleAsync<int>(new CommandDefinition(insert, values, cancellationToken: cancellationToken));
        else
            await connection.ExecuteAsync(new CommandDefinition(update, values, cancellationToken: cancellationToken));
        return id;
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
            IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NULL
                SELECT ID, DistrictCode, EventDateTime, SubStation, Comment, AlarmType, PhaseTarget, StartTime,
                       WeatherCondition, CauseofOutage AS CauseOfOutage, Location,
                       CAST(NULL AS nvarchar(50)) AS FuseSize, LocationAssociate AS LocationAssociated
                FROM dbo.MomentaryOutage WHERE ID=@Id;
            ELSE
                SELECT ID, DistrictCode, EventDateTime, SubStation, Comment, AlarmType, PhaseTarget, StartTime,
                       WeatherCondition, CauseofOutage AS CauseOfOutage, Location, FuseSize,
                       LocationAssociate AS LocationAssociated
                FROM dbo.MomentaryOutage WHERE ID=@Id;
            """;
        await using var connection = connections.CreateMomentaryOutage();
        return await connection.QuerySingleOrDefaultAsync<OutageEdit>(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<int> SaveOutageAsync(OutageEdit outage, string user, CancellationToken cancellationToken = default)
    {
        const string insert = """
            IF NOT EXISTS (SELECT 1 FROM dbo.Feeders WHERE ID=@SubStation AND DistrictCode=@DistrictCode)
                THROW 50001, 'The selected feeder does not belong to the selected district.', 1;
            IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NULL
                INSERT dbo.MomentaryOutage (DistrictCode, EventDateTime, SubStation, Comment, AlarmType, PhaseTarget, StartTime, WeatherCondition, CauseofOutage, Location, LocationAssociate)
                OUTPUT INSERTED.ID VALUES (@DistrictCode, @EventDateTime, @SubStation, @Comment, @AlarmType, @PhaseTarget, @StartTime, @WeatherCondition, @CauseOfOutage, @Location, @LocationAssociated);
            ELSE IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NOT NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NULL
                INSERT dbo.MomentaryOutage (DistrictCode, EventDateTime, SubStation, Comment, AlarmType, PhaseTarget, StartTime, WeatherCondition, CauseofOutage, Location, FuseSize, LocationAssociate)
                OUTPUT INSERTED.ID VALUES (@DistrictCode, @EventDateTime, @SubStation, @Comment, @AlarmType, @PhaseTarget, @StartTime, @WeatherCondition, @CauseOfOutage, @Location, @FuseSize, @LocationAssociated);
            ELSE IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NOT NULL
                INSERT dbo.MomentaryOutage (DistrictCode, EventDateTime, SubStation, Comment, AlarmType, PhaseTarget, StartTime, WeatherCondition, CauseofOutage, Location, EmployeeUser, LocationAssociate)
                OUTPUT INSERTED.ID VALUES (@DistrictCode, @EventDateTime, @SubStation, @Comment, @AlarmType, @PhaseTarget, @StartTime, @WeatherCondition, @CauseOfOutage, @Location, @User, @LocationAssociated);
            ELSE
                INSERT dbo.MomentaryOutage (DistrictCode, EventDateTime, SubStation, Comment, AlarmType, PhaseTarget, StartTime, WeatherCondition, CauseofOutage, Location, FuseSize, EmployeeUser, LocationAssociate)
                OUTPUT INSERTED.ID VALUES (@DistrictCode, @EventDateTime, @SubStation, @Comment, @AlarmType, @PhaseTarget, @StartTime, @WeatherCondition, @CauseOfOutage, @Location, @FuseSize, @User, @LocationAssociated);
            """;
        const string update = """
            IF NOT EXISTS (SELECT 1 FROM dbo.Feeders WHERE ID=@SubStation AND DistrictCode=@DistrictCode)
                THROW 50001, 'The selected feeder does not belong to the selected district.', 1;
            IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NULL
                UPDATE dbo.MomentaryOutage SET DistrictCode=@DistrictCode, EventDateTime=@EventDateTime, SubStation=@SubStation,
                  Comment=@Comment, AlarmType=@AlarmType, PhaseTarget=@PhaseTarget, StartTime=@StartTime, WeatherCondition=@WeatherCondition,
                  CauseofOutage=@CauseOfOutage, Location=@Location, LocationAssociate=@LocationAssociated WHERE ID=@Id;
            ELSE IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NOT NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NULL
                UPDATE dbo.MomentaryOutage SET DistrictCode=@DistrictCode, EventDateTime=@EventDateTime, SubStation=@SubStation,
                  Comment=@Comment, AlarmType=@AlarmType, PhaseTarget=@PhaseTarget, StartTime=@StartTime, WeatherCondition=@WeatherCondition,
                  CauseofOutage=@CauseOfOutage, Location=@Location, FuseSize=@FuseSize, LocationAssociate=@LocationAssociated WHERE ID=@Id;
            ELSE IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NOT NULL
                UPDATE dbo.MomentaryOutage SET DistrictCode=@DistrictCode, EventDateTime=@EventDateTime, SubStation=@SubStation,
                  Comment=@Comment, AlarmType=@AlarmType, PhaseTarget=@PhaseTarget, StartTime=@StartTime, WeatherCondition=@WeatherCondition,
                  CauseofOutage=@CauseOfOutage, Location=@Location, EmployeeUser=@User, LocationAssociate=@LocationAssociated WHERE ID=@Id;
            ELSE
                UPDATE dbo.MomentaryOutage SET DistrictCode=@DistrictCode, EventDateTime=@EventDateTime, SubStation=@SubStation,
                  Comment=@Comment, AlarmType=@AlarmType, PhaseTarget=@PhaseTarget, StartTime=@StartTime, WeatherCondition=@WeatherCondition,
                  CauseofOutage=@CauseOfOutage, Location=@Location, FuseSize=@FuseSize, EmployeeUser=@User, LocationAssociate=@LocationAssociated WHERE ID=@Id;
            SELECT @Id;
            """;
        await using var connection = connections.CreateMomentaryOutage();
        return await connection.QuerySingleAsync<int>(new CommandDefinition(outage.Id == 0 ? insert : update, new
        {
            outage.Id,
            outage.DistrictCode,
            outage.EventDateTime,
            outage.SubStation,
            outage.Comment,
            outage.AlarmType,
            outage.PhaseTarget,
            outage.StartTime,
            outage.WeatherCondition,
            outage.CauseOfOutage,
            outage.Location,
            outage.FuseSize,
            outage.LocationAssociated,
            User = string.IsNullOrWhiteSpace(user) ? "development" : user.Trim()
        }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OutageReportItem>> GetOutageReportAsync(DateTime from, DateTime to, int? districtId, int? feederId = null, string? location = null, CancellationToken cancellationToken = default)
    {
        const string sql = """
            IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NULL
                SELECT outage.ID, outage.EventDateTime, outage.StartTime, district.DistrictName AS District,
                       feeder.Recloser + ' - ' + feeder.FeederName AS Feeder,
                       alarm.AlarmType, phase.PhaseCode, outage.LocationAssociate AS LocationAssociated,
                       outage.Location, CAST(NULL AS nvarchar(50)) AS FuseSize,
                       outage.CauseofOutage AS Cause, outage.WeatherCondition,
                       CAST(NULL AS nvarchar(256)) AS EmployeeUser, outage.Comment
                FROM dbo.MomentaryOutage outage
                JOIN dbo.Districts district ON district.ID=outage.DistrictCode
                JOIN dbo.Feeders feeder ON feeder.ID=outage.SubStation
                JOIN dbo.AlarmType alarm ON alarm.ID=outage.AlarmType
                LEFT JOIN dbo.PhaseCodes phase ON phase.ID=outage.PhaseTarget
                WHERE outage.EventDateTime >= @From AND outage.EventDateTime < DATEADD(day, 1, @To)
                  AND (@DistrictId IS NULL OR outage.DistrictCode=@DistrictId)
                  AND (@FeederId IS NULL OR outage.SubStation=@FeederId)
                  AND (@Location = '' OR outage.Location LIKE '%' + @Location + '%')
                ORDER BY outage.EventDateTime DESC, outage.ID DESC;
            ELSE IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NOT NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NULL
                SELECT outage.ID, outage.EventDateTime, outage.StartTime, district.DistrictName AS District,
                       feeder.Recloser + ' - ' + feeder.FeederName AS Feeder,
                       alarm.AlarmType, phase.PhaseCode, outage.LocationAssociate AS LocationAssociated,
                       outage.Location, outage.FuseSize, outage.CauseofOutage AS Cause, outage.WeatherCondition, outage.Comment
                FROM dbo.MomentaryOutage outage
                JOIN dbo.Districts district ON district.ID=outage.DistrictCode
                JOIN dbo.Feeders feeder ON feeder.ID=outage.SubStation
                JOIN dbo.AlarmType alarm ON alarm.ID=outage.AlarmType
                LEFT JOIN dbo.PhaseCodes phase ON phase.ID=outage.PhaseTarget
                WHERE outage.EventDateTime >= @From AND outage.EventDateTime < DATEADD(day, 1, @To)
                  AND (@DistrictId IS NULL OR outage.DistrictCode=@DistrictId)
                  AND (@FeederId IS NULL OR outage.SubStation=@FeederId)
                  AND (@Location = '' OR outage.Location LIKE '%' + @Location + '%')
                ORDER BY outage.EventDateTime DESC, outage.ID DESC;
            ELSE IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NULL AND COL_LENGTH(N'dbo.MomentaryOutage', N'EmployeeUser') IS NOT NULL
                SELECT outage.ID, outage.EventDateTime, outage.StartTime, district.DistrictName AS District,
                       feeder.Recloser + ' - ' + feeder.FeederName AS Feeder,
                       alarm.AlarmType, phase.PhaseCode, outage.LocationAssociate AS LocationAssociated,
                       outage.Location, CAST(NULL AS nvarchar(50)) AS FuseSize, outage.CauseofOutage AS Cause,
                       outage.WeatherCondition, outage.EmployeeUser, outage.Comment
                FROM dbo.MomentaryOutage outage
                JOIN dbo.Districts district ON district.ID=outage.DistrictCode
                JOIN dbo.Feeders feeder ON feeder.ID=outage.SubStation
                JOIN dbo.AlarmType alarm ON alarm.ID=outage.AlarmType
                LEFT JOIN dbo.PhaseCodes phase ON phase.ID=outage.PhaseTarget
                WHERE outage.EventDateTime >= @From AND outage.EventDateTime < DATEADD(day, 1, @To)
                  AND (@DistrictId IS NULL OR outage.DistrictCode=@DistrictId)
                  AND (@FeederId IS NULL OR outage.SubStation=@FeederId)
                  AND (@Location = '' OR outage.Location LIKE '%' + @Location + '%')
                ORDER BY outage.EventDateTime DESC, outage.ID DESC;
            ELSE
                SELECT outage.ID, outage.EventDateTime, outage.StartTime, district.DistrictName AS District,
                       feeder.Recloser + ' - ' + feeder.FeederName AS Feeder,
                       alarm.AlarmType, phase.PhaseCode, outage.LocationAssociate AS LocationAssociated,
                       outage.Location, outage.FuseSize, outage.CauseofOutage AS Cause, outage.WeatherCondition,
                       outage.EmployeeUser, outage.Comment
                FROM dbo.MomentaryOutage outage
                JOIN dbo.Districts district ON district.ID=outage.DistrictCode
                JOIN dbo.Feeders feeder ON feeder.ID=outage.SubStation
                JOIN dbo.AlarmType alarm ON alarm.ID=outage.AlarmType
                LEFT JOIN dbo.PhaseCodes phase ON phase.ID=outage.PhaseTarget
                WHERE outage.EventDateTime >= @From AND outage.EventDateTime < DATEADD(day, 1, @To)
                  AND (@DistrictId IS NULL OR outage.DistrictCode=@DistrictId)
                  AND (@FeederId IS NULL OR outage.SubStation=@FeederId)
                  AND (@Location = '' OR outage.Location LIKE '%' + @Location + '%')
                ORDER BY outage.EventDateTime DESC, outage.ID DESC;
            """;
        await using var connection = connections.CreateMomentaryOutage();
        return (await connection.QueryAsync<OutageReportItem>(new CommandDefinition(sql, new
        {
            From = from.Date,
            To = to.Date,
            DistrictId = districtId,
            FeederId = feederId,
            Location = (location ?? string.Empty).Trim()
        }, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<DistrictOutageTotal>> GetDistrictOutageTotalsAsync(DateTime from, DateTime to, int? districtId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT feeder.ID AS FeederId, feeder.Recloser + ' - ' + feeder.FeederName AS Feeder,
                   COUNT(*) AS Operations
            FROM dbo.MomentaryOutage outage
            JOIN dbo.Feeders feeder ON feeder.ID=outage.SubStation
            WHERE outage.EventDateTime >= @From AND outage.EventDateTime < DATEADD(day, 1, @To)
              AND (@DistrictId IS NULL OR outage.DistrictCode=@DistrictId)
            GROUP BY feeder.ID, feeder.Recloser, feeder.FeederName
            ORDER BY feeder.Recloser, feeder.FeederName;
            """;
        await using var connection = connections.CreateMomentaryOutage();
        return (await connection.QueryAsync<DistrictOutageTotal>(new CommandDefinition(sql, new { From = from.Date, To = to.Date, DistrictId = districtId }, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<MonthlyOutageTotal>> GetMonthlyOutageTotalsAsync(int year, int? districtId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT feeder.ID AS FeederId, feeder.Recloser + ' - ' + feeder.FeederName AS Feeder,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=1 THEN 1 ELSE 0 END) AS Jan,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=2 THEN 1 ELSE 0 END) AS Feb,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=3 THEN 1 ELSE 0 END) AS Mar,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=4 THEN 1 ELSE 0 END) AS Apr,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=5 THEN 1 ELSE 0 END) AS May,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=6 THEN 1 ELSE 0 END) AS Jun,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=7 THEN 1 ELSE 0 END) AS Jul,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=8 THEN 1 ELSE 0 END) AS Aug,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=9 THEN 1 ELSE 0 END) AS Sep,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=10 THEN 1 ELSE 0 END) AS Oct,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=11 THEN 1 ELSE 0 END) AS Nov,
                   SUM(CASE WHEN MONTH(outage.EventDateTime)=12 THEN 1 ELSE 0 END) AS Dec,
                   COUNT(*) AS Total
            FROM dbo.MomentaryOutage outage
            JOIN dbo.Feeders feeder ON feeder.ID=outage.SubStation
            WHERE outage.EventDateTime >= DATEFROMPARTS(@Year, 1, 1)
              AND outage.EventDateTime < DATEFROMPARTS(@Year + 1, 1, 1)
              AND (@DistrictId IS NULL OR outage.DistrictCode=@DistrictId)
            GROUP BY feeder.ID, feeder.Recloser, feeder.FeederName
            ORDER BY feeder.Recloser, feeder.FeederName;
            """;
        await using var connection = connections.CreateMomentaryOutage();
        return (await connection.QueryAsync<MonthlyOutageTotal>(new CommandDefinition(sql, new { Year = year, DistrictId = districtId }, cancellationToken: cancellationToken))).AsList();
    }

    public async Task<IReadOnlyList<int>> GetOutageReportYearsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT DISTINCT YEAR(EventDateTime) FROM dbo.MomentaryOutage ORDER BY YEAR(EventDateTime) DESC;";
        await using var connection = connections.CreateMomentaryOutage();
        return (await connection.QueryAsync<int>(new CommandDefinition(sql, cancellationToken: cancellationToken))).AsList();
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
