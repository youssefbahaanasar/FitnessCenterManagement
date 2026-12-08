# Fitness Center Management System

## Project description

A Windows desktop application for managing a fitness center. It stores members, trainers, membership plans, subscriptions, attendance, and user accounts in SQL Server. Trainers can create workout plans for their assigned members. Members can check their subscription status and view active workout plans by phone number through a TCP network lookup.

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
- Socket reads, writes, and database queries use async APIs so network and database waiting does not block the Windows Forms UI thread.
- Excel report export runs on a worker task, reports progress to the UI, and supports cancellation.
- Password hashing and verification run on worker tasks so the CPU-intensive PBKDF2 work does not freeze the UI.

## Network application features

- The TCP client and server exchange UTF-8 JSON messages framed by newline characters.
- A client sends a `MEMBER_STATUS` request containing a phone number. The server responds with the member's current membership status and active trainer workout plans.
- The server logs connections and requests, accepts multiple clients, and reads current data from the SQL Server database.
- Member and plan data is retrieved from the database at request time; the network lookup does not use static sample data.
