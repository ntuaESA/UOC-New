SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF EXISTS
    (
        SELECT 1
        FROM sys.check_constraints
        WHERE parent_object_id = OBJECT_ID(N'dbo.Logbook')
          AND name = N'CK_Logbook_Utility'
    )
        ALTER TABLE dbo.Logbook DROP CONSTRAINT CK_Logbook_Utility;

    ALTER TABLE dbo.Logbook ADD CONSTRAINT CK_Logbook_Utility CHECK
    (
        Utility IS NULL OR Utility IN
        (
            N'Gas',
            N'Water',
            N'Electric',
            N'Telecommunication',
            N'Safety',
            N'Site Inspection',
            N'EMS',
            N'Email',
            N'Other'
        )
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
