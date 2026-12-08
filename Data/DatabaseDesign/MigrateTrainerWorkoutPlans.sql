USE FitnessCenterDB;
GO

IF COL_LENGTH(N'dbo.Users', N'TrainerId') IS NULL
    ALTER TABLE dbo.Users ADD TrainerId INT NULL;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Users_Role' AND parent_object_id=OBJECT_ID(N'dbo.Users') AND definition NOT LIKE N'%Trainer%')
    ALTER TABLE dbo.Users DROP CONSTRAINT CK_Users_Role;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Users_Role' AND parent_object_id=OBJECT_ID(N'dbo.Users'))
    ALTER TABLE dbo.Users ADD CONSTRAINT CK_Users_Role CHECK (Role IN (N'Admin', N'Receptionist', N'Trainer'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Users_TrainerLink' AND parent_object_id=OBJECT_ID(N'dbo.Users'))
    ALTER TABLE dbo.Users ADD CONSTRAINT CK_Users_TrainerLink CHECK
        ((Role=N'Trainer' AND TrainerId IS NOT NULL) OR (Role<>N'Trainer' AND TrainerId IS NULL));
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_Users_Trainers' AND parent_object_id=OBJECT_ID(N'dbo.Users'))
    ALTER TABLE dbo.Users ADD CONSTRAINT FK_Users_Trainers FOREIGN KEY (TrainerId) REFERENCES dbo.Trainers(TrainerId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Users_TrainerId' AND object_id=OBJECT_ID(N'dbo.Users'))
    CREATE UNIQUE INDEX UX_Users_TrainerId ON dbo.Users(TrainerId) WHERE TrainerId IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.TrainerWorkoutPlans', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TrainerWorkoutPlans (
        TrainerWorkoutPlanId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        TrainerId INT NOT NULL REFERENCES dbo.Trainers(TrainerId),
        MemberId INT NOT NULL REFERENCES dbo.Members(MemberId),
        Title NVARCHAR(120) NOT NULL,
        Details NVARCHAR(MAX) NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_TrainerWorkoutPlans_IsActive DEFAULT (1),
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_TrainerWorkoutPlans_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_TrainerWorkoutPlans_Dates CHECK (EndDate >= StartDate)
    );
END;
GO
