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

For an existing database, run `Data/DatabaseDesign/MigrateGenderConstraint.sql`, `Data/DatabaseDesign/MigrateSubscriptionActiveAndSpecializations.sql`, and `Data/DatabaseDesign/MigrateTrainerWorkoutPlans.sql` once each. Then run the seed script again to populate specialization suggestions. Do not run these migrations instead of the full schema on an empty database.

## Database behavior

- UI data is retrieved from SQL Server through `FitnessDataService`; lookup data is bound to the relevant controls, and report exports are generated from retrieved rows.
- Query results use `SqlDataAdapter.Fill` to populate disconnected `DataTable` objects.
- Initial admin creation and attendance check-in use `SqlTransaction` with commit/rollback. Attendance also has a filtered unique index to prevent two open check-ins for one member.
- Member, trainer, plan, and user deactivation is a soft deactivation. Related subscriptions and attendance remain available for history, while dashboards and eligibility checks reflect inactive records.
- Subscription status is calculated from dates and active member/plan records. Subscription end date and default price are based on the selected plan; the operator can adjust them before saving.
- Database errors during runtime should be resolved by checking that SQL Server/LocalDB is installed and that the connection string points to the correct instance.

## Trainer accounts and workout plans

- An administrator creates a Trainer login from User Management and links it to that trainer's profile. A trainer can sign in and manage workout plans only for members assigned to them through a subscription.
- Each workout plan stores its member, title, training details, date range, and active status in `dbo.TrainerWorkoutPlans`.
- The login screen's **Check membership / trainer plan** button opens a phone-number lookup. It sends the request to the TCP server and displays the membership status plus active workout plans returned by the server; the lookup screen does not query SQL Server directly.

## Async reports and TCP membership lookup

- The Reports screen exports its current grid snapshot on a worker task. The progress bar tracks rows written to the Excel file. Cancel stops serialization and removes the temporary file; the report can be exported again.
- The TCP server starts automatically on port `5055` before the login screen, so membership lookup works without signing in first. The **TCP Server** screen shows its state and lets staff stop or restart it. The server accepts multiple simultaneous clients and logs connections/requests.
- Open **TCP Client** one or more times from the left menu. For same-computer testing, leave the address as `127.0.0.1`; use the server's listening port. Enter a member phone and select **Check membership**. The server reads current member/subscription state from the database and returns a response over the same UTF-8 JSON/newline-framed TCP connection.
- To test multiple clients, keep the server running and open two TCP Client windows before querying from both. Stop the server to close the listener and connected sockets cleanly.
- In the login screen's member lookup, use `127.0.0.1` when the server is running on the same computer. For a different computer, enter the server computer's LAN IP and allow inbound TCP traffic on the selected port in Windows Firewall. If another instance already owns port `5055`, this instance can still connect to that server.
