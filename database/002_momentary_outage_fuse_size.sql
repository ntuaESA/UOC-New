BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.MomentaryOutage', N'FuseSize') IS NULL
        EXEC sys.sp_executesql N'ALTER TABLE dbo.MomentaryOutage ADD FuseSize nvarchar(50) NULL;';

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
