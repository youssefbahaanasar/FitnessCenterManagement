USE FitnessCenterDB;
GO

IF COL_LENGTH(N'dbo.Subscriptions', N'IsActive') IS NULL
    ALTER TABLE dbo.Subscriptions
    ADD IsActive BIT NOT NULL CONSTRAINT DF_Subscriptions_IsActive DEFAULT (1);
GO

IF OBJECT_ID(N'dbo.TrainerSpecializations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrainerSpecializations (
        TrainerSpecializationId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL UNIQUE
    );
END;
GO
