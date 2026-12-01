# Fitness Center Management

## Requirements

- Windows with .NET 9 Desktop Runtime/SDK.
- SQL Server LocalDB (installed with Visual Studio) or SQL Server Express. The default connection in `Data/DatabaseConnection.cs` targets `(localdb)\MSSQLLocalDB`.

## New database setup

1. Open SQL Server Management Studio or Visual Studio's SQL Server Object Explorer and connect to `(localdb)\MSSQLLocalDB`.
2. Run `Data/DatabaseDesign/FitnessCenterDB.sql` to create the database and tables.
3. Run `Data/DatabaseDesign/SeedFitnessCenterDB.sql` to insert the starter membership plans. This script is safe to run more than once.
4. Start the app. On a database with no users, the first-run screen asks you to create the administrator username and password. Passwords are stored as PBKDF2 hashes; there is no shared/default password.
5. Sign in with that administrator account and add your own members, trainers, and plans.

For an existing database, run `Data/DatabaseDesign/MigrateGenderConstraint.sql` and `Data/DatabaseDesign/MigrateSubscriptionActiveAndSpecializations.sql` once each. Then run the seed script again to populate specialization suggestions. Do not run these migrations instead of the full schema on an empty database.

## Database behavior

- UI data is retrieved from SQL Server through `FitnessDataService`; lookup data is bound to the relevant controls, and report exports are generated from retrieved rows.
- Query results use `SqlDataAdapter.Fill` to populate disconnected `DataTable` objects.
- Initial admin creation and attendance check-in use `SqlTransaction` with commit/rollback. Attendance also has a filtered unique index to prevent two open check-ins for one member.
- Member, trainer, plan, and user deactivation is a soft deactivation. Related subscriptions and attendance remain available for history, while dashboards and eligibility checks reflect inactive records.
- Subscription status is calculated from dates and active member/plan records. Subscription end date and default price are based on the selected plan; the operator can adjust them before saving.
- Database errors during runtime should be resolved by checking that SQL Server/LocalDB is installed and that the connection string points to the correct instance.
