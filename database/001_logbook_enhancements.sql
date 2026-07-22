SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.Logbook', N'Utility') IS NULL
        EXEC sys.sp_executesql N'ALTER TABLE dbo.Logbook ADD Utility nvarchar(30) NULL;';

    IF COL_LENGTH(N'dbo.Logbook', N'RepairNotificationRequired') IS NULL
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.Logbook ADD RepairNotificationRequired bit NOT NULL
                CONSTRAINT DF_Logbook_RepairNotificationRequired DEFAULT (0) WITH VALUES;';

    IF COL_LENGTH(N'dbo.Logbook', N'RepairNotificationNumber') IS NULL
        EXEC sys.sp_executesql N'ALTER TABLE dbo.Logbook ADD RepairNotificationNumber nvarchar(100) NULL;';

    IF COL_LENGTH(N'dbo.Logbook', N'RepairNotificationCreatedDate') IS NULL
        EXEC sys.sp_executesql N'ALTER TABLE dbo.Logbook ADD RepairNotificationCreatedDate datetime2(0) NULL;';

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.check_constraints
        WHERE parent_object_id = OBJECT_ID(N'dbo.Logbook') AND name = N'CK_Logbook_Utility'
    )
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.Logbook ADD CONSTRAINT CK_Logbook_Utility CHECK
                (Utility IS NULL OR Utility IN
                    (N''Gas'', N''Water'', N''Electric'', N''Telecommunication'', N''Other''));';

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.check_constraints
        WHERE parent_object_id = OBJECT_ID(N'dbo.Logbook') AND name = N'CK_Logbook_RepairNotification'
    )
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.Logbook ADD CONSTRAINT CK_Logbook_RepairNotification CHECK
                (RepairNotificationRequired = 1 OR
                 (RepairNotificationNumber IS NULL AND RepairNotificationCreatedDate IS NULL));';

    IF NOT EXISTS
    (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Logbook') AND name = N'IX_Logbook_Utility'
    )
        EXEC sys.sp_executesql N'CREATE INDEX IX_Logbook_Utility ON dbo.Logbook (Utility);';

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
