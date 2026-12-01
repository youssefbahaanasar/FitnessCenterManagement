USE FitnessCenterDB;
GO

-- Safe to run more than once. No demo credentials are inserted; first admin is
-- created by the application's first-run setup wizard.
IF NOT EXISTS (SELECT 1 FROM dbo.MembershipPlans WHERE Name = N'Monthly')
    INSERT INTO dbo.MembershipPlans (Name, DurationDays, Price, IsActive) VALUES (N'Monthly', 30, 500.00, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.MembershipPlans WHERE Name = N'Quarterly')
    INSERT INTO dbo.MembershipPlans (Name, DurationDays, Price, IsActive) VALUES (N'Quarterly', 90, 1350.00, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.MembershipPlans WHERE Name = N'Annual')
    INSERT INTO dbo.MembershipPlans (Name, DurationDays, Price, IsActive) VALUES (N'Annual', 365, 4800.00, 1);

IF OBJECT_ID(N'dbo.TrainerSpecializations', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Personal Training') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Personal Training');
    IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Strength Training') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Strength Training');
    IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Cardio') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Cardio');
    IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Bodybuilding') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Bodybuilding');
    IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Yoga') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Yoga');
    IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Nutrition') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Nutrition');
END;
GO
