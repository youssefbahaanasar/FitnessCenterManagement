-- Run this once against an existing FitnessCenterDB database.
USE FitnessCenterDB;
GO

-- Convert values removed from the application to unspecified before tightening the constraint.
UPDATE dbo.Members SET Gender = NULL WHERE Gender = N'Other';
GO

IF EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = N'CK_Members_Gender'
      AND parent_object_id = OBJECT_ID(N'dbo.Members')
)
    ALTER TABLE dbo.Members DROP CONSTRAINT CK_Members_Gender;
GO

ALTER TABLE dbo.Members
ADD CONSTRAINT CK_Members_Gender CHECK (Gender IN (N'Male', N'Female'));
GO
