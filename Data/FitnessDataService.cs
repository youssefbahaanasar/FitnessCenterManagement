using Microsoft.Data.SqlClient;
using System.Data;

namespace FitnessCenterManagement.Data;

public sealed class FitnessDataService
{
    public async Task EnsureCompatibilitySchemaAsync()
    {
        const string sql = """
            IF COL_LENGTH(N'dbo.Subscriptions', N'IsActive') IS NULL
                ALTER TABLE dbo.Subscriptions ADD IsActive BIT NOT NULL CONSTRAINT DF_Subscriptions_IsActive DEFAULT (1);

            IF OBJECT_ID(N'dbo.TrainerSpecializations', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.TrainerSpecializations (
                    TrainerSpecializationId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    Name NVARCHAR(100) NOT NULL UNIQUE
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Personal Training') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Personal Training');
            IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Strength Training') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Strength Training');
            IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Cardio') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Cardio');
            IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Bodybuilding') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Bodybuilding');
            IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Yoga') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Yoga');
            IF NOT EXISTS (SELECT 1 FROM dbo.TrainerSpecializations WHERE Name=N'Nutrition') INSERT INTO dbo.TrainerSpecializations (Name) VALUES (N'Nutrition');

            IF COL_LENGTH(N'dbo.Users', N'TrainerId') IS NULL
                ALTER TABLE dbo.Users ADD TrainerId INT NULL;

            IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Users_Role' AND parent_object_id=OBJECT_ID(N'dbo.Users') AND definition NOT LIKE N'%Trainer%')
                ALTER TABLE dbo.Users DROP CONSTRAINT CK_Users_Role;
            IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Users_Role' AND parent_object_id=OBJECT_ID(N'dbo.Users'))
                ALTER TABLE dbo.Users ADD CONSTRAINT CK_Users_Role CHECK (Role IN (N'Admin', N'Receptionist', N'Trainer'));
            IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name=N'CK_Users_TrainerLink' AND parent_object_id=OBJECT_ID(N'dbo.Users'))
                ALTER TABLE dbo.Users ADD CONSTRAINT CK_Users_TrainerLink CHECK
                    ((Role=N'Trainer' AND TrainerId IS NOT NULL) OR (Role<>N'Trainer' AND TrainerId IS NULL));

            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name=N'FK_Users_Trainers' AND parent_object_id=OBJECT_ID(N'dbo.Users'))
                ALTER TABLE dbo.Users ADD CONSTRAINT FK_Users_Trainers FOREIGN KEY (TrainerId) REFERENCES dbo.Trainers(TrainerId);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'UX_Users_TrainerId' AND object_id=OBJECT_ID(N'dbo.Users'))
                CREATE UNIQUE INDEX UX_Users_TrainerId ON dbo.Users(TrainerId) WHERE TrainerId IS NOT NULL;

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
            """;

        using var connection = DatabaseConnection.GetConnection();
        await connection.OpenAsync();
        using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            using var command = new SqlCommand(sql, connection, transaction);
            await command.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<DataTable> GetMembersAsync(string search = "")
    {
        const string sql = """
            SELECT MemberId, FullName, Phone, CASE WHEN Gender IN (N'Male', N'Female') THEN Gender END AS Gender, JoinDate, IsActive
            FROM dbo.Members
            WHERE FullName LIKE @Search OR Phone LIKE @Search
            ORDER BY MemberId DESC;
            """;
        return await QueryAsync(sql, command => command.Parameters.Add("@Search", SqlDbType.NVarChar, 150).Value = $"%{search}%");
    }

    public Task<DataTable> GetMemberAsync(int id) => QueryAsync(
        "SELECT MemberId, FullName, Phone, Email, DateOfBirth, CASE WHEN Gender IN (N'Male', N'Female') THEN Gender END AS Gender, IsActive FROM dbo.Members WHERE MemberId=@Id;",
        command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);

    public Task UpdateMemberAsync(int id, string name, string phone, string? email, DateTime? birthDate, string? gender, bool active) => ExecuteAsync("""
        UPDATE dbo.Members SET FullName=@Name, Phone=@Phone, Email=@Email, DateOfBirth=@BirthDate, Gender=@Gender, IsActive=@Active
        WHERE MemberId=@Id;
        """, command =>
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;
        command.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value = phone;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = (object?)email ?? DBNull.Value;
        command.Parameters.Add("@BirthDate", SqlDbType.Date).Value = (object?)birthDate ?? DBNull.Value;
        command.Parameters.Add("@Gender", SqlDbType.NVarChar, 20).Value = (object?)gender ?? DBNull.Value;
        command.Parameters.Add("@Active", SqlDbType.Bit).Value = active;
    });

    public async Task<DataTable> GetTrainersAsync(string search = "")
    {
        const string sql = """
            SELECT TrainerId, FullName, Phone, Specialization, HireDate, IsActive
            FROM dbo.Trainers
            WHERE FullName LIKE @Search OR Phone LIKE @Search
            ORDER BY TrainerId DESC;
            """;
        return await QueryAsync(sql, command => command.Parameters.Add("@Search", SqlDbType.NVarChar, 150).Value = $"%{search}%");
    }

    public Task<DataTable> GetTrainerAsync(int id) => QueryAsync(
        "SELECT TrainerId, FullName, Phone, Specialization, HireDate, IsActive FROM dbo.Trainers WHERE TrainerId=@Id;",
        command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);

    public Task UpdateTrainerAsync(int id, string name, string phone, string? specialization, DateTime? hireDate, bool active) => ExecuteAsync("""
        UPDATE dbo.Trainers SET FullName=@Name, Phone=@Phone, Specialization=@Specialization, HireDate=@HireDate, IsActive=@Active
        WHERE TrainerId=@Id;
        """, command =>
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;
        command.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value = phone;
        command.Parameters.Add("@Specialization", SqlDbType.NVarChar, 100).Value = (object?)specialization ?? DBNull.Value;
        command.Parameters.Add("@HireDate", SqlDbType.Date).Value = (object?)hireDate ?? DBNull.Value;
        command.Parameters.Add("@Active", SqlDbType.Bit).Value = active;
    });

    public Task<DataTable> GetPlanAsync(int id) => QueryAsync(
        "SELECT MembershipPlanId, Name, DurationDays, Price, IsActive FROM dbo.MembershipPlans WHERE MembershipPlanId=@Id;",
        command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);

    public Task<DataTable> GetSubscriptionAsync(int id) => QueryAsync("""
        SELECT SubscriptionId, MemberId, MembershipPlanId, TrainerId, PaymentMethod, StartDate, EndDate, AmountPaid, IsActive
        FROM dbo.Subscriptions WHERE SubscriptionId=@Id;
        """, command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);

    public Task UpdateSubscriptionAsync(int id, int memberId, int planId, int? trainerId, string payment, DateTime startDate, DateTime endDate, decimal amount, bool active) => ExecuteAsync("""
        UPDATE dbo.Subscriptions SET MemberId=@MemberId, MembershipPlanId=@PlanId, TrainerId=@TrainerId,
          PaymentMethod=@Payment, StartDate=@StartDate, EndDate=@EndDate, AmountPaid=@Amount, IsActive=@Active
        WHERE SubscriptionId=@Id;
        """, command =>
    {
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@MemberId", SqlDbType.Int).Value = memberId;
        command.Parameters.Add("@PlanId", SqlDbType.Int).Value = planId;
        command.Parameters.Add("@TrainerId", SqlDbType.Int).Value = (object?)trainerId ?? DBNull.Value;
        command.Parameters.Add("@Payment", SqlDbType.NVarChar, 20).Value = payment;
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = startDate.Date;
        command.Parameters.Add("@EndDate", SqlDbType.Date).Value = endDate.Date;
        var amountParameter = command.Parameters.Add("@Amount", SqlDbType.Decimal);
        amountParameter.Precision = 10; amountParameter.Scale = 2; amountParameter.Value = amount;
        command.Parameters.Add("@Active", SqlDbType.Bit).Value = active;
    });

    public async Task<DataTable> GetSubscriptionsAsync(string search = "", string status = "All")
    {
        const string sql = """
            SELECT s.SubscriptionId, m.FullName AS MemberName, p.Name AS PlanName,
                   CASE WHEN t.TrainerId IS NULL THEN N'--'
                        WHEN t.IsActive = 0 THEN CONCAT(t.FullName, N' (Inactive)') ELSE t.FullName END AS TrainerName,
                   s.StartDate, s.EndDate,
                   s.AmountPaid, s.PaymentMethod,
                   CASE WHEN s.IsActive = 0 OR m.IsActive = 0 OR p.IsActive = 0 THEN N'Inactive'
                        WHEN s.StartDate > CONVERT(date, GETDATE()) THEN N'Upcoming'
                        WHEN s.EndDate < CONVERT(date, GETDATE()) THEN N'Expired' ELSE N'Active' END AS Status
            FROM dbo.Subscriptions s
            INNER JOIN dbo.Members m ON m.MemberId = s.MemberId
            INNER JOIN dbo.MembershipPlans p ON p.MembershipPlanId = s.MembershipPlanId
            LEFT JOIN dbo.Trainers t ON t.TrainerId = s.TrainerId
            WHERE (m.FullName LIKE @Search OR p.Name LIKE @Search OR t.FullName LIKE @Search)
              AND (@Status = N'All'
                   OR (@Status = N'Inactive' AND (s.IsActive = 0 OR m.IsActive = 0 OR p.IsActive = 0))
                   OR (@Status = N'Upcoming' AND s.IsActive = 1 AND m.IsActive = 1 AND p.IsActive = 1 AND s.StartDate > CONVERT(date, GETDATE()))
                   OR (@Status = N'Active' AND s.IsActive = 1 AND m.IsActive = 1 AND p.IsActive = 1 AND s.StartDate <= CONVERT(date, GETDATE()) AND s.EndDate >= CONVERT(date, GETDATE()))
                   OR (@Status = N'Expired' AND s.IsActive = 1 AND m.IsActive = 1 AND p.IsActive = 1 AND s.EndDate < CONVERT(date, GETDATE())))
            ORDER BY s.SubscriptionId DESC;
            """;
        return await QueryAsync(sql, command =>
        {
            command.Parameters.Add("@Search", SqlDbType.NVarChar, 150).Value = $"%{search}%";
            command.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = status;
        });
    }

    public Task<DataTable> GetActiveMembersAsync(bool includeInactive = false) => QueryAsync(
        "SELECT MemberId, FullName FROM dbo.Members WHERE IsActive = 1 OR @IncludeInactive = 1 ORDER BY FullName;",
        command => command.Parameters.Add("@IncludeInactive", SqlDbType.Bit).Value = includeInactive);

    public Task<DataTable> GetActivePlansAsync(bool includeInactive = false) => QueryAsync(
        "SELECT MembershipPlanId, Name, DurationDays, Price FROM dbo.MembershipPlans WHERE IsActive = 1 OR @IncludeInactive = 1 ORDER BY Name;",
        command => command.Parameters.Add("@IncludeInactive", SqlDbType.Bit).Value = includeInactive);

    public Task<DataTable> GetActiveTrainersAsync(bool includeInactive = false) => QueryAsync(
        "SELECT TrainerId, FullName FROM dbo.Trainers WHERE IsActive = 1 OR @IncludeInactive = 1 ORDER BY FullName;",
        command => command.Parameters.Add("@IncludeInactive", SqlDbType.Bit).Value = includeInactive);

    public Task<DataTable> GetTrainerSpecializationsAsync() => QueryAsync(
        "SELECT Name FROM dbo.TrainerSpecializations ORDER BY Name;", _ => { });

    public Task<DataTable> GetPlansAsync(string search = "") => QueryAsync("""
        SELECT MembershipPlanId, Name, DurationDays, Price, IsActive
        FROM dbo.MembershipPlans WHERE Name LIKE @Search ORDER BY MembershipPlanId DESC;
        """, command => command.Parameters.Add("@Search", SqlDbType.NVarChar, 100).Value = $"%{search}%");

    public Task<DataTable> GetUsersAsync() => QueryAsync("""
        SELECT UserId, Username, Role, IsActive, CreatedAt FROM dbo.Users ORDER BY UserId DESC;
        """, _ => { });

    public Task<DataTable> GetUserAsync(int id) => QueryAsync(
        "SELECT UserId, Username, Role, IsActive, TrainerId FROM dbo.Users WHERE UserId=@Id;",
        command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);

    public Task<DataTable> GetAttendanceAsync(string search = "") => QueryAsync("""
        SELECT a.AttendanceId, m.MemberId, m.FullName, a.CheckInTime, a.CheckOutTime
        FROM dbo.Attendance a INNER JOIN dbo.Members m ON m.MemberId = a.MemberId
        WHERE CONVERT(date, a.CheckInTime) = CONVERT(date, GETDATE())
          AND (m.FullName LIKE @Search OR m.Phone LIKE @Search)
        ORDER BY a.CheckInTime DESC;
        """, command => command.Parameters.Add("@Search", SqlDbType.NVarChar, 150).Value = $"%{search}%");

    public Task<DataTable> FindMemberForAttendanceAsync(string search) => QueryAsync("""
        SELECT TOP (1) m.MemberId, m.FullName, m.IsActive, p.Name AS PlanName,
               s.StartDate, s.EndDate,
               CASE WHEN m.IsActive = 1 AND s.SubscriptionId IS NOT NULL THEN 1 ELSE 0 END AS IsEligible
               ,CASE WHEN EXISTS (SELECT 1 FROM dbo.Attendance a WHERE a.MemberId=m.MemberId AND a.CheckOutTime IS NULL) THEN 1 ELSE 0 END AS HasOpenCheckIn
        FROM dbo.Members m
        OUTER APPLY (SELECT TOP (1) s.SubscriptionId, s.StartDate, s.EndDate, s.MembershipPlanId
                     FROM dbo.Subscriptions s
                     INNER JOIN dbo.MembershipPlans mp ON mp.MembershipPlanId=s.MembershipPlanId AND mp.IsActive=1
                     WHERE s.MemberId = m.MemberId AND s.IsActive=1 AND s.StartDate <= CONVERT(date, GETDATE())
                       AND s.EndDate >= CONVERT(date, GETDATE())
                     ORDER BY s.EndDate DESC) s
        LEFT JOIN dbo.MembershipPlans p ON p.MembershipPlanId = s.MembershipPlanId
        WHERE m.FullName = @Search OR m.Phone = @Search
        ORDER BY m.MemberId;
        """, command => command.Parameters.Add("@Search", SqlDbType.NVarChar, 150).Value = search);

    public Task<DataTable> GetNetworkMemberStatusAsync(string phone) => QueryAsync("""
        SELECT TOP (1) m.FullName, m.IsActive AS MemberIsActive,
               s.SubscriptionId, s.IsActive AS SubscriptionIsActive,
               p.Name AS PlanName, p.IsActive AS PlanIsActive, s.StartDate, s.EndDate,
               CASE WHEN s.SubscriptionId IS NOT NULL AND s.StartDate > CONVERT(date, GETDATE()) THEN 1 ELSE 0 END AS IsUpcoming,
               CASE WHEN s.SubscriptionId IS NOT NULL AND s.EndDate < CONVERT(date, GETDATE()) THEN 1 ELSE 0 END AS IsExpired
        FROM dbo.Members m
        OUTER APPLY (
            SELECT TOP (1) s.SubscriptionId, s.IsActive, s.StartDate, s.EndDate, s.MembershipPlanId
            FROM dbo.Subscriptions s WHERE s.MemberId=m.MemberId
            ORDER BY CASE WHEN s.IsActive=1 AND s.StartDate <= CONVERT(date, GETDATE()) AND s.EndDate >= CONVERT(date, GETDATE()) THEN 0 ELSE 1 END,
                     s.StartDate DESC, s.SubscriptionId DESC
        ) s
        LEFT JOIN dbo.MembershipPlans p ON p.MembershipPlanId=s.MembershipPlanId
        WHERE m.Phone=@Phone;
        """, command => command.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value = phone);

    public Task<DataTable> GetMembersAssignedToTrainerAsync(int trainerId) => QueryAsync("""
        SELECT DISTINCT m.MemberId, m.FullName
        FROM dbo.Members m
        INNER JOIN dbo.Subscriptions s ON s.MemberId=m.MemberId AND s.TrainerId=@TrainerId
        WHERE m.IsActive=1
        ORDER BY m.FullName;
        """, command => command.Parameters.Add("@TrainerId", SqlDbType.Int).Value = trainerId);

    public Task<DataTable> GetTrainerWorkoutPlansAsync(int trainerId) => QueryAsync("""
        SELECT w.TrainerWorkoutPlanId, w.MemberId, m.FullName AS MemberName, w.Title, w.Details,
               w.StartDate, w.EndDate, w.IsActive
        FROM dbo.TrainerWorkoutPlans w
        INNER JOIN dbo.Members m ON m.MemberId=w.MemberId
        WHERE w.TrainerId=@TrainerId
        ORDER BY w.IsActive DESC, w.EndDate DESC, w.Title;
        """, command => command.Parameters.Add("@TrainerId", SqlDbType.Int).Value = trainerId);

    public Task<DataTable> GetTrainerWorkoutPlanAsync(int trainerId, int planId) => QueryAsync("""
        SELECT TrainerWorkoutPlanId, MemberId, Title, Details, StartDate, EndDate, IsActive
        FROM dbo.TrainerWorkoutPlans WHERE TrainerId=@TrainerId AND TrainerWorkoutPlanId=@PlanId;
        """, command =>
    {
        command.Parameters.Add("@TrainerId", SqlDbType.Int).Value = trainerId;
        command.Parameters.Add("@PlanId", SqlDbType.Int).Value = planId;
    });

    public Task InsertTrainerWorkoutPlanAsync(int trainerId, int memberId, string title, string details, DateTime startDate, DateTime endDate, bool active) => ExecuteAsync("""
        IF NOT EXISTS (SELECT 1 FROM dbo.Subscriptions WHERE TrainerId=@TrainerId AND MemberId=@MemberId)
            THROW 50011, 'The selected member is not assigned to this trainer.', 1;
        INSERT INTO dbo.TrainerWorkoutPlans (TrainerId, MemberId, Title, Details, StartDate, EndDate, IsActive)
        VALUES (@TrainerId, @MemberId, @Title, @Details, @StartDate, @EndDate, @Active);
        """, command => AddWorkoutPlanParameters(command, trainerId, memberId, title, details, startDate, endDate, active));

    public Task UpdateTrainerWorkoutPlanAsync(int trainerId, int planId, int memberId, string title, string details, DateTime startDate, DateTime endDate, bool active) => ExecuteAsync("""
        IF NOT EXISTS (SELECT 1 FROM dbo.Subscriptions WHERE TrainerId=@TrainerId AND MemberId=@MemberId)
            THROW 50011, 'The selected member is not assigned to this trainer.', 1;
        UPDATE dbo.TrainerWorkoutPlans SET MemberId=@MemberId, Title=@Title, Details=@Details,
            StartDate=@StartDate, EndDate=@EndDate, IsActive=@Active
        WHERE TrainerId=@TrainerId AND TrainerWorkoutPlanId=@PlanId;
        IF @@ROWCOUNT=0 THROW 50012, 'Workout plan was not found for this trainer.', 1;
        """, command =>
    {
        AddWorkoutPlanParameters(command, trainerId, memberId, title, details, startDate, endDate, active);
        command.Parameters.Add("@PlanId", SqlDbType.Int).Value = planId;
    });

    public Task<DataTable> GetMemberWorkoutPlansAsync(string phone) => QueryAsync("""
        SELECT w.Title, w.Details, w.StartDate, w.EndDate, t.FullName AS TrainerName
        FROM dbo.Members m
        INNER JOIN dbo.TrainerWorkoutPlans w ON w.MemberId=m.MemberId AND w.IsActive=1
        INNER JOIN dbo.Trainers t ON t.TrainerId=w.TrainerId AND t.IsActive=1
        WHERE m.Phone=@Phone AND m.IsActive=1
          AND EXISTS (
              SELECT 1 FROM dbo.Subscriptions s
              INNER JOIN dbo.MembershipPlans p ON p.MembershipPlanId=s.MembershipPlanId AND p.IsActive=1
              WHERE s.MemberId=m.MemberId AND s.TrainerId=w.TrainerId AND s.IsActive=1
                AND s.StartDate <= CONVERT(date, GETDATE()) AND s.EndDate >= CONVERT(date, GETDATE())
          )
        ORDER BY w.StartDate DESC, w.Title;
        """, command => command.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value = phone);

    public Task<DataTable> GetAttendanceMemberSuggestionsAsync(string search) => QueryAsync("""
        SELECT TOP (8) m.MemberId, m.FullName, m.Phone, m.IsActive,
               p.Name AS PlanName, s.EndDate,
               CASE WHEN m.IsActive = 1 AND s.SubscriptionId IS NOT NULL THEN 1 ELSE 0 END AS IsEligible,
               CASE WHEN EXISTS (SELECT 1 FROM dbo.Attendance a WHERE a.MemberId=m.MemberId AND a.CheckOutTime IS NULL) THEN 1 ELSE 0 END AS HasOpenCheckIn
        FROM dbo.Members m
        OUTER APPLY (SELECT TOP (1) s.SubscriptionId, s.StartDate, s.EndDate, s.MembershipPlanId
                     FROM dbo.Subscriptions s
                     INNER JOIN dbo.MembershipPlans mp ON mp.MembershipPlanId=s.MembershipPlanId AND mp.IsActive=1
                     WHERE s.MemberId=m.MemberId AND s.IsActive=1 AND s.StartDate <= CONVERT(date, GETDATE()) AND s.EndDate >= CONVERT(date, GETDATE())
                     ORDER BY s.EndDate DESC) s
        LEFT JOIN dbo.MembershipPlans p ON p.MembershipPlanId=s.MembershipPlanId
        WHERE m.FullName LIKE @Search OR m.Phone LIKE @Search
        ORDER BY CASE WHEN m.FullName=@Exact OR m.Phone=@Exact THEN 0 ELSE 1 END, m.FullName;
        """, command =>
    {
        command.Parameters.Add("@Search", SqlDbType.NVarChar, 150).Value = $"%{search}%";
        command.Parameters.Add("@Exact", SqlDbType.NVarChar, 150).Value = search;
    });

    public Task<DataTable> GetDashboardMetricsAsync() => QueryAsync("""
        SELECT
          (SELECT COUNT(*) FROM dbo.Members WHERE IsActive = 1) AS Members,
          (SELECT COUNT(*) FROM dbo.Trainers WHERE IsActive = 1) AS Trainers,
          (SELECT COUNT(*) FROM dbo.Subscriptions s
             INNER JOIN dbo.Members m ON m.MemberId=s.MemberId AND m.IsActive=1
             INNER JOIN dbo.MembershipPlans p ON p.MembershipPlanId=s.MembershipPlanId AND p.IsActive=1
             WHERE s.IsActive=1 AND s.StartDate <= CONVERT(date, GETDATE()) AND s.EndDate >= CONVERT(date, GETDATE())) AS ActiveSubscriptions,
          (SELECT COUNT(*) FROM dbo.Subscriptions s
             INNER JOIN dbo.Members m ON m.MemberId=s.MemberId
             INNER JOIN dbo.MembershipPlans p ON p.MembershipPlanId=s.MembershipPlanId
             WHERE s.IsActive=0 OR m.IsActive=0 OR p.IsActive=0
                OR (s.EndDate < CONVERT(date, GETDATE()) AND s.StartDate <= CONVERT(date, GETDATE()))) AS ExpiredSubscriptions,
          (SELECT COUNT(*) FROM dbo.Attendance WHERE CONVERT(date, CheckInTime) = CONVERT(date, GETDATE())) AS CheckIns;
        """, _ => { });

    public Task<DataTable> GetDatabaseInfoAsync() => QueryAsync(
        "SELECT @@SERVERNAME AS ServerName, DB_NAME() AS DatabaseName;", _ => { });

    public async Task<bool> HasUsersAsync()
    {
        using var connection = DatabaseConnection.GetConnection();
        using var command = new SqlCommand("SELECT COUNT_BIG(*) FROM dbo.Users;", connection);
        await connection.OpenAsync();
        return Convert.ToInt64(await command.ExecuteScalarAsync()) > 0;
    }

    public async Task CreateInitialAdminAsync(string username, string passwordHash)
    {
        using var connection = DatabaseConnection.GetConnection();
        await connection.OpenAsync();
        using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            using var countCommand = new SqlCommand("SELECT COUNT_BIG(*) FROM dbo.Users WITH (UPDLOCK, HOLDLOCK);", connection, transaction);
            if (Convert.ToInt64(await countCommand.ExecuteScalarAsync()) != 0)
                throw new InvalidOperationException("An account has already been created. Sign in instead.");

            using var insertCommand = new SqlCommand("INSERT INTO dbo.Users (Username, PasswordHash, Role, IsActive) VALUES (@Username, @Hash, N'Admin', 1);", connection, transaction);
            insertCommand.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username;
            insertCommand.Parameters.Add("@Hash", SqlDbType.NVarChar, 255).Value = passwordHash;
            await insertCommand.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public Task<DataTable> GetAttendanceTrendAsync() => QueryAsync("""
        SELECT CONVERT(date, CheckInTime) AS AttendanceDate, COUNT(*) AS CheckIns
        FROM dbo.Attendance
        WHERE CheckInTime >= DATEADD(day, -6, CONVERT(date, GETDATE()))
        GROUP BY CONVERT(date, CheckInTime);
        """, _ => { });

    public Task<DataTable> GetReportAsync(string reportType, DateTime from, DateTime to) => reportType switch
    {
        "Members" => QueryAsync("""
            SELECT FullName AS MemberName, Phone, CASE WHEN Gender IN (N'Male', N'Female') THEN Gender ELSE N'--' END AS PlanName,
                   JoinDate AS StartDate, CAST(NULL AS date) AS EndDate, CAST(0 AS decimal(10,2)) AS Amount,
                   CASE WHEN IsActive = 1 THEN N'Active' ELSE N'Inactive' END AS Status
            FROM dbo.Members WHERE JoinDate >= @From AND JoinDate < DATEADD(day, 1, @To) ORDER BY JoinDate DESC;
            """, command => AddDateRange(command, from, to)),
        "Attendance" => QueryAsync("""
            SELECT m.FullName AS MemberName, N'Check in' AS PlanName,
                   a.CheckInTime AS StartDate, a.CheckOutTime AS EndDate,
                   CAST(0 AS decimal(10,2)) AS Amount, N'' AS Status
            FROM dbo.Attendance a INNER JOIN dbo.Members m ON m.MemberId = a.MemberId
            WHERE a.CheckInTime >= @From AND a.CheckInTime < DATEADD(day, 1, @To)
            ORDER BY a.CheckInTime DESC;
            """, command => AddDateRange(command, from, to)),
        _ => QueryAsync("""
            SELECT m.FullName AS MemberName, p.Name AS PlanName, s.StartDate, s.EndDate, s.AmountPaid AS Amount,
                   CASE WHEN s.IsActive = 0 OR m.IsActive = 0 OR p.IsActive = 0 THEN N'Inactive'
                        WHEN s.StartDate > CONVERT(date, GETDATE()) THEN N'Upcoming'
                        WHEN s.EndDate < CONVERT(date, GETDATE()) THEN N'Expired' ELSE N'Active' END AS Status
            FROM dbo.Subscriptions s INNER JOIN dbo.Members m ON m.MemberId = s.MemberId
            INNER JOIN dbo.MembershipPlans p ON p.MembershipPlanId = s.MembershipPlanId
            WHERE s.StartDate >= @From AND s.StartDate < DATEADD(day, 1, @To) ORDER BY s.StartDate DESC;
            """, command => AddDateRange(command, from, to))
    };

    public Task InsertPlanAsync(string name, int duration, decimal price, bool active) => ExecuteAsync("""
        INSERT INTO dbo.MembershipPlans (Name, DurationDays, Price, IsActive) VALUES (@Name, @Duration, @Price, @Active);
        """, command => AddPlanParameters(command, name, duration, price, active));

    public Task UpdatePlanAsync(int id, string name, int duration, decimal price, bool active) => ExecuteAsync("""
        UPDATE dbo.MembershipPlans SET Name=@Name, DurationDays=@Duration, Price=@Price, IsActive=@Active
        WHERE MembershipPlanId=@Id;
        """, command => { AddPlanParameters(command, name, duration, price, active); command.Parameters.Add("@Id", SqlDbType.Int).Value = id; });

    public Task DeactivatePlanAsync(int id) => ExecuteAsync(
        "UPDATE dbo.MembershipPlans SET IsActive=0 WHERE MembershipPlanId=@Id;", command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);

    public Task InsertUserAsync(string username, string passwordHash, string role, bool active, int? trainerId) => ExecuteAsync("""
        INSERT INTO dbo.Users (Username, PasswordHash, Role, IsActive, TrainerId)
        VALUES (@Username, @Hash, @Role, @Active, @TrainerId);
        """, command => AddUserParameters(command, username, role, active, passwordHash, trainerId));

    public Task UpdateUserAsync(int id, string username, string role, bool active, string? passwordHash, int? trainerId) => ExecuteAsync("""
        UPDATE dbo.Users SET Username=@Username, Role=@Role, IsActive=@Active,
          PasswordHash=COALESCE(@Hash, PasswordHash), TrainerId=@TrainerId WHERE UserId=@Id;
        """, command => { AddUserParameters(command, username, role, active, passwordHash, trainerId); command.Parameters.Add("@Id", SqlDbType.Int).Value = id; });

    public Task DeactivateUserAsync(int id) => ExecuteAsync(
        "UPDATE dbo.Users SET IsActive=0 WHERE UserId=@Id;", command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);

    public async Task CheckInAsync(int memberId)
    {
        using var connection = DatabaseConnection.GetConnection();
        await connection.OpenAsync();
        using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            const string eligibilitySql = """
                SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Members WHERE MemberId=@MemberId AND IsActive=1)
                  AND EXISTS (SELECT 1 FROM dbo.Subscriptions s INNER JOIN dbo.MembershipPlans p ON p.MembershipPlanId=s.MembershipPlanId AND p.IsActive=1
                              WHERE s.MemberId=@MemberId AND s.IsActive=1 AND s.StartDate <= CONVERT(date, GETDATE()) AND s.EndDate >= CONVERT(date, GETDATE()))
                  AND NOT EXISTS (SELECT 1 FROM dbo.Attendance WHERE MemberId=@MemberId AND CheckOutTime IS NULL)
                  THEN 1 ELSE 0 END;
                """;
            using var checkCommand = new SqlCommand(eligibilitySql, connection, transaction);
            checkCommand.Parameters.Add("@MemberId", SqlDbType.Int).Value = memberId;
            if (Convert.ToInt32(await checkCommand.ExecuteScalarAsync()) != 1)
                throw new InvalidOperationException("Member is inactive, has no current subscription, or already checked in.");

            using var insertCommand = new SqlCommand("INSERT INTO dbo.Attendance (MemberId) VALUES (@MemberId);", connection, transaction);
            insertCommand.Parameters.Add("@MemberId", SqlDbType.Int).Value = memberId;
            await insertCommand.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public Task CheckOutAsync(int attendanceId) => ExecuteAsync("""
        UPDATE dbo.Attendance SET CheckOutTime=SYSDATETIME()
        WHERE AttendanceId=@Id AND CheckOutTime IS NULL;
        IF @@ROWCOUNT = 0 THROW 50002, 'This attendance record is already checked out.', 1;
        """, command => command.Parameters.Add("@Id", SqlDbType.Int).Value = attendanceId);

    public Task DeleteSubscriptionAsync(int id) => ExecuteAsync(
        "DELETE FROM dbo.Subscriptions WHERE SubscriptionId=@Id;", command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);

    private static void AddDateRange(SqlCommand command, DateTime from, DateTime to)
    {
        command.Parameters.Add("@From", SqlDbType.DateTime2).Value = from.Date;
        command.Parameters.Add("@To", SqlDbType.DateTime2).Value = to.Date;
    }

    private static void AddPlanParameters(SqlCommand command, string name, int duration, decimal price, bool active)
    {
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;
        command.Parameters.Add("@Duration", SqlDbType.Int).Value = duration;
        var priceParameter = command.Parameters.Add("@Price", SqlDbType.Decimal);
        priceParameter.Precision = 10; priceParameter.Scale = 2; priceParameter.Value = price;
        command.Parameters.Add("@Active", SqlDbType.Bit).Value = active;
    }

    private static void AddUserParameters(SqlCommand command, string username, string role, bool active, string? passwordHash, int? trainerId)
    {
        command.Parameters.Add("@Username", SqlDbType.NVarChar, 50).Value = username;
        command.Parameters.Add("@Role", SqlDbType.NVarChar, 20).Value = role;
        command.Parameters.Add("@Active", SqlDbType.Bit).Value = active;
        command.Parameters.Add("@Hash", SqlDbType.NVarChar, 255).Value = (object?)passwordHash ?? DBNull.Value;
        command.Parameters.Add("@TrainerId", SqlDbType.Int).Value = (object?)trainerId ?? DBNull.Value;
    }

    private static void AddWorkoutPlanParameters(SqlCommand command, int trainerId, int memberId, string title, string details, DateTime startDate, DateTime endDate, bool active)
    {
        command.Parameters.Add("@TrainerId", SqlDbType.Int).Value = trainerId;
        command.Parameters.Add("@MemberId", SqlDbType.Int).Value = memberId;
        command.Parameters.Add("@Title", SqlDbType.NVarChar, 120).Value = title;
        command.Parameters.Add("@Details", SqlDbType.NVarChar, -1).Value = details;
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = startDate.Date;
        command.Parameters.Add("@EndDate", SqlDbType.Date).Value = endDate.Date;
        command.Parameters.Add("@Active", SqlDbType.Bit).Value = active;
    }

    public Task InsertMemberAsync(string name, string phone, string? email, DateTime? dateOfBirth, string? gender, bool active = true) => ExecuteAsync("""
        INSERT INTO dbo.Members (FullName, Phone, Email, DateOfBirth, Gender, IsActive)
        VALUES (@Name, @Phone, @Email, @DateOfBirth, @Gender, @Active);
        """, command =>
    {
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;
        command.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value = phone;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = (object?)email ?? DBNull.Value;
        command.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value = (object?)dateOfBirth ?? DBNull.Value;
        command.Parameters.Add("@Gender", SqlDbType.NVarChar, 20).Value = (object?)gender ?? DBNull.Value;
        command.Parameters.Add("@Active", SqlDbType.Bit).Value = active;
    });

    public Task InsertTrainerAsync(string name, string phone, string? specialization, DateTime? hireDate, bool active = true) => ExecuteAsync("""
        INSERT INTO dbo.Trainers (FullName, Phone, Specialization, HireDate, IsActive)
        VALUES (@Name, @Phone, @Specialization, @HireDate, @Active);
        """, command =>
    {
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = name;
        command.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value = phone;
        command.Parameters.Add("@Specialization", SqlDbType.NVarChar, 100).Value = (object?)specialization ?? DBNull.Value;
        command.Parameters.Add("@HireDate", SqlDbType.Date).Value = (object?)hireDate ?? DBNull.Value;
        command.Parameters.Add("@Active", SqlDbType.Bit).Value = active;
    });

    public Task InsertSubscriptionAsync(int memberId, int planId, int? trainerId, string payment, DateTime startDate, DateTime endDate, decimal amount, bool active) => ExecuteAsync("""
        INSERT INTO dbo.Subscriptions (MemberId, MembershipPlanId, TrainerId, PaymentMethod, StartDate, EndDate, AmountPaid, IsActive)
        VALUES (@MemberId, @PlanId, @TrainerId, @Payment, @StartDate, @EndDate, @Amount, @Active);
        """, command =>
    {
        command.Parameters.Add("@MemberId", SqlDbType.Int).Value = memberId;
        command.Parameters.Add("@PlanId", SqlDbType.Int).Value = planId;
        command.Parameters.Add("@TrainerId", SqlDbType.Int).Value = (object?)trainerId ?? DBNull.Value;
        command.Parameters.Add("@Payment", SqlDbType.NVarChar, 20).Value = payment;
        command.Parameters.Add("@StartDate", SqlDbType.Date).Value = startDate.Date;
        command.Parameters.Add("@EndDate", SqlDbType.Date).Value = endDate.Date;
        command.Parameters.Add("@Amount", SqlDbType.Decimal).Value = amount;
        command.Parameters.Add("@Active", SqlDbType.Bit).Value = active;
    });

    public Task DeactivateMemberAsync(int id) => ExecuteAsync(
        "UPDATE dbo.Members SET IsActive = 0 WHERE MemberId = @Id;", command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);

    public Task DeactivateTrainerAsync(int id) => ExecuteAsync(
        "UPDATE dbo.Trainers SET IsActive = 0 WHERE TrainerId = @Id;", command => command.Parameters.Add("@Id", SqlDbType.Int).Value = id);

    private static Task<DataTable> QueryAsync(string sql, Action<SqlCommand> addParameters) => Task.Run(() =>
    {
        using var connection = DatabaseConnection.GetConnection();
        using var command = new SqlCommand(sql, connection);
        addParameters(command);
        using var adapter = new SqlDataAdapter(command);
        var result = new DataSet();
        adapter.Fill(result, "Results");
        return result.Tables["Results"]!;
    });

    private static async Task ExecuteAsync(string sql, Action<SqlCommand> addParameters)
    {
        using var connection = DatabaseConnection.GetConnection();
        using var command = new SqlCommand(sql, connection);
        addParameters(command);
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }
}
