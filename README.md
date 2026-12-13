# Fitness Center Management System

## Project description

A Windows desktop application for managing a fitness center. It stores members, trainers, membership plans, subscriptions, attendance, and user accounts in SQL Server. Trainers can create workout plans for their assigned members. Members can check their subscription status and view active workout plans by phone number through a TCP network lookup.

## Problem definition and requirements

Fitness centers need accurate, current records for members, trainers, plans, subscriptions, payments, and attendance. Paper records or disconnected files make it harder to keep information consistent, verify membership eligibility, and review activity. Members also need a way to check their status and assigned workout plans when they are away from the reception desk.

### Objectives

- Centralize fitness center records in a SQL Server database.
- Simplify member, trainer, plan, subscription, attendance, and account management.
- Let trainers maintain workout plans for eligible members assigned to them.
- Provide management statistics and Excel reports.
- Allow a member to retrieve current membership and workout-plan information over TCP.
- Keep the interface responsive during database, network, and report-export operations.

### Users and actors

| Actor | Main responsibilities |
|---|---|
| Administrator | Manage application users and all management records and reports. |
| Receptionist | Handle front-desk records such as members, subscriptions, and attendance, subject to role permissions. |
| Trainer | View assigned members and create or edit their workout plans. |
| Member | Use the public network lookup to check membership status and active workout plans by registered phone number; members do not sign in to the desktop application. |

### Main functional requirements

- Authenticate active staff accounts and create the first administrator on an empty database.
- Create, view, edit, search, and filter members, trainers, membership plans, subscriptions, attendance records, and user accounts as permitted by the signed-in role.
- Deactivate records where history must be retained; deactivation is reflected in derived membership eligibility and related screens.
- Validate user input, including required fields, dates, payment values, and attendance eligibility.
- Suggest matching members while a name or phone number is typed in the attendance screen.
- Assign trainers through subscriptions and let trainers manage workout plans for members assigned to them.
- Bind database results to data grids and lookup controls, display dashboard statistics, and export reports to Excel.
- Exchange member-status requests between TCP clients and the server, including requests from multiple concurrent clients.

## Project modules and UI features

- **Authentication and users:** first-run administrator setup, role-aware sign-in, active-account checks, PBKDF2 password hashing, and user management.
- **Member and trainer management:** searchable lists, add/edit forms, specialization suggestions with optional custom text, and deactivation.
- **Plans and subscriptions:** plan duration and price management, subscription editing, date and amount defaults derived from the selected plan, and active/expired status calculation.
- **Attendance:** live member suggestions, eligibility checks before check-in, check-out, and attendance history.
- **Trainer workout plans:** trainer-scoped plan lists and editing for members assigned to that trainer.
- **Dashboard and reports:** database-backed totals, charts, date-filtered reports, and Excel export with progress and cancellation.
- **Networking:** a TCP server screen, a TCP client screen, and a public member lookup available from login.

The Windows Forms UI uses `DataGridView`, `BindingSource`/data binding, `ComboBox`, date and numeric inputs, event handlers, custom sidebar styling, and a progress bar for report export. List screens support search or filtering where applicable. Records are loaded from the database rather than static sample lists.

### GDI+ visualizations

The Dashboard draws two database-backed charts with GDI+ (`System.Drawing.Graphics`, pens, brushes, and anti-aliasing) in the `Paint` events of `DashboardUserControl` controls. The attendance bar chart shows check-ins by day for the latest seven days. The subscription donut chart shows the active versus expired/inactive subscription split. Both panels redraw when resized.

## Technologies

| Technology | Use |
|---|---|
| C# and .NET 9 for Windows | Application logic and runtime. |
| Windows Forms | Desktop screens, controls, and event handling. |
| SQL Server LocalDB / SQL Server Express | Persistent relational database. |
| ADO.NET with `Microsoft.Data.SqlClient` | Parameterized SQL queries, commands, and asynchronous database access. |
| `SqlTransaction` | Atomic first-administrator creation and attendance check-in, including eligibility checks. |
| GDI+ (`System.Drawing`) | Dashboard charts and custom UI drawing. |
| TCP/IP and UTF-8 JSON | Client/server member-status lookup protocol. |
| Tasks and asynchronous APIs | Non-blocking UI database/network work and concurrent client handling. |
| PBKDF2 | Password hashing and verification. |
| Excel `.xlsx` / Open XML | Report workbook export. |
| Visual Studio and .NET CLI | Development, build, and run. |

## Requirements

- Windows 10 or later.
- .NET 9 SDK with Windows Forms support (or Visual Studio with the .NET desktop development workload).
- SQL Server LocalDB or SQL Server Express for the full management application. The default connection string targets `(localdb)\MSSQLLocalDB`.
- Allow inbound TCP traffic on port `5055` in Windows Firewall when clients connect from other computers.

## Build and run

From the repository folder in PowerShell:

```powershell
dotnet restore FitnessCenterManagement.slnx
dotnet build FitnessCenterManagement.slnx
dotnet run --project FitnessCenterManagement.csproj
```

Alternatively, open `FitnessCenterManagement.slnx` in Visual Studio, restore NuGet packages, set `FitnessCenterManagement` as the startup project, then choose **Start**.

## Database setup

### New database

1. Start SQL Server LocalDB or SQL Server Express.
2. Open SQL Server Management Studio or Visual Studio's SQL Server Object Explorer and connect to the SQL Server instance.
3. Run `Data/DatabaseDesign/FitnessCenterDB.sql` to create the database and tables.
4. Run `Data/DatabaseDesign/SeedFitnessCenterDB.sql` to insert starter membership plans and trainer specialization suggestions. The seed script can be run more than once.
5. Check `Data/DatabaseConnection.cs` and update the connection string if the SQL Server instance is not `(localdb)\MSSQLLocalDB`.
6. Run the application. On first launch, create an administrator username and password in the setup screen.

### Existing database

Run these scripts against the existing `FitnessCenterDB` database, in order, if they have not already been applied:

1. `Data/DatabaseDesign/MigrateGenderConstraint.sql`
2. `Data/DatabaseDesign/MigrateSubscriptionActiveAndSpecializations.sql`
3. `Data/DatabaseDesign/MigrateTrainerWorkoutPlans.sql`
4. `Data/DatabaseDesign/SeedFitnessCenterDB.sql`

Do not run migration scripts instead of `FitnessCenterDB.sql` on a new, empty database. The migrations preserve existing records; the full schema script creates a fresh database.

### Transactions and data integrity

The application uses ADO.NET `SqlTransaction` with serializable isolation for compatibility-schema updates, initial administrator creation, and attendance check-in. For first-run setup, it checks that no user exists and inserts the administrator as one atomic operation. Check-in rechecks member eligibility and the absence of an open attendance record before inserting. Each operation commits on success and rolls back on failure. Database constraints and a filtered unique index provide additional protection against invalid references and duplicate open check-ins.

CRUD screens use parameterized ADO.NET commands. Records that need to remain in operational history are deactivated instead of physically deleted; their active state is reflected in related screens and membership eligibility checks.

## Starting the server

When the database is available, the app starts its TCP server automatically on port `5055` before showing the login screen. It stays running while users log out and return to the login screen, and stops when the application closes. The **TCP Server** screen shows server activity and can stop or restart the listener.

## Connecting a client

### Member lookup from the login screen

1. Make sure the server computer is running the application and the TCP server is active.
2. Select **Check membership / trainer plan** on the login screen.
3. Enter the server address, port, and the member's registered phone number, then select **Check**.
4. The server queries SQL Server and returns the membership state and active workout plans.

The lookup screen communicates over TCP and does not query SQL Server directly. A client computer can use the network lookup without a local database connection by choosing **Open network lookup** if the startup database connection fails.

### TCP Client screen

After signing in, open **TCP Client**, enter the server address and port, select **Connect**, then enter the member phone and choose **Check membership**. Multiple client windows can connect to the server concurrently.

## IP address and port

- **Port:** `5055` by default. The server screen can be used to stop or restart the server on a different port; clients must use the same port.
- **Same computer:** use `127.0.0.1` as the server address.
- **Different computers on the same network:** enter the server computer's LAN IPv4 address (for example, `192.168.1.20`). Find it on the server computer with `ipconfig`. Allow inbound TCP traffic on the server port in Windows Firewall.
- The server listens on available network interfaces. Ensure client and server can reach each other and that the selected port is not already occupied by another service.

## Multithreading and asynchronous programming

- TCP accepts connections asynchronously. Each accepted client is handled in its own asynchronous task, allowing multiple clients to request membership information without serially blocking each other.
- Socket reads and writes use async APIs. Database commands use ADO.NET async methods where available, while result queries run on worker tasks so waiting for SQL Server does not block the Windows Forms UI thread.
- Excel report export runs on a worker task, reports progress to the UI, and supports cancellation.
- Password hashing and verification run on worker tasks so the CPU-intensive PBKDF2 work does not freeze the UI.

## Network application features

- The TCP client and server exchange UTF-8 JSON messages framed by newline characters.
- A client sends a `MEMBER_STATUS` request containing a phone number. The server responds with the member's current membership status and active trainer workout plans.
- The server logs connections and requests, accepts multiple clients, and reads current data from the SQL Server database.
- Member and plan data is retrieved from the database at request time; the network lookup does not use static sample data.

## Exception handling and reliability

- Startup reports database connection and setup errors to the user; when the database is unavailable, the separate network lookup can still be opened if a reachable server is available.
- Forms validate input before saving and display database or validation errors without silently accepting failed writes.
- Network requests handle invalid messages, timeouts, cancellation, and client disconnections; the server uses cancellation during shutdown and awaits its active client handlers.
- Attendance eligibility is checked before check-in and again in the transaction. Database constraints provide a final safeguard against invalid data.
- Excel export reports progress, supports cancellation, and writes to a temporary file before replacing the destination workbook.

## Project structure and configuration

- `FitnessCenterManagement.slnx` and `FitnessCenterManagement.csproj` — Visual Studio solution and .NET project configuration.
- `Forms/` and `userControls/` — login/startup, main window, network forms, management screens, and trainer workout-plan UI.
- `Data/DatabaseConnection.cs` and `Data/FitnessDataService.cs` — connection configuration and ADO.NET data operations.
- `Data/DatabaseDesign/` — database creation, seed, and migration SQL scripts.
- `Services/` — authentication/password hashing, TCP server/client protocol, and Excel report export.
- `Resources/`, `Properties/Resources.resx`, and `Icons/` — application imagery, embedded resources, and UI icons.

The default connection string is defined in `Data/DatabaseConnection.cs`. The TCP port defaults to `5055` and can be changed on the TCP Server screen; connected clients must use the same port. The project targets `net9.0-windows` and references `Microsoft.Data.SqlClient` through the project file.

## Final verification checklist

Before evaluation, verify that:

1. The solution restores, builds, and starts on Windows.
2. The schema and seed scripts run successfully, and first-run setup creates an administrator on an empty database.
3. Login, role permissions, member/trainer/plan/subscription/user screens, attendance check-in and check-out, and trainer workout plans work against the database.
4. Search, filtering, input validation, and database-backed data grids display the expected records.
5. Dashboard totals and charts reflect database records, and reports can be exported to Excel.
6. TCP server and client can exchange member-status requests on the configured address and port, including requests from more than one client.
7. Database, network, and export errors are handled, and background operations leave the interface responsive.

These are manual checks for the final integrated application; the repository does not include a separate automated test project.
