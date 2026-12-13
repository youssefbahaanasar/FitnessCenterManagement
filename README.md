# Fitness Center Management System

A Windows Desktop Application built with C# and Windows Forms to manage fitness center operations, including members, trainers, subscriptions, attendance, workout plans, and user accounts.

## 1. Problem Definition & Requirements

### Project Name
Fitness Center Management System

### Project Description
Fitness Center Management System is a Windows desktop application designed to simplify and organize fitness center operations. It provides a centralized system for managing members, trainers, membership plans, subscriptions, attendance records, workout plans, and user accounts using SQL Server.

The system also provides TCP-based network communication, allowing members to check their subscription status and view their active workout plans remotely using their registered phone numbers.

### Problem Definition
Managing a fitness center manually can lead to data inconsistency, difficulties tracking subscriptions and attendance, and inefficient communication between administrators, trainers, and members.

This project addresses these challenges by providing a centralized database-driven application that automates daily management operations and enables network-based member information lookup.

### Project Objectives
- Centralize fitness center data management.
- Simplify member and trainer management.
- Manage membership plans and subscriptions.
- Track member attendance.
- Allow trainers to create workout plans for assigned members.
- Provide reports and statistics for management.
- Support secure user authentication.
- Enable remote membership and workout plan lookup through TCP communication.
- Improve reliability and responsiveness through asynchronous programming.

### Target Users & Main Actors

| User | Responsibilities |
|---|---|
| Administrator | Manage members, trainers, plans, subscriptions, attendance, and user accounts. |
| Trainer | Manage assigned members and create workout plans. |
| Member | Check subscription status and view active workout plans. |

### Main Functional Requirements
- User authentication and administrator account setup.
- Member management.
- Trainer management.
- Membership plan management.
- Subscription management.
- Attendance tracking.
- Trainer workout plan management.
- Search, filtering, and data validation.
- Reports and statistics.
- Database-driven data storage.
- TCP-based membership lookup.
- Support for multiple simultaneous network clients.

---

## 2. Main Project Modules & Features

### 2.1 Authentication Module
- User login.
- Initial administrator account setup.
- Password hashing and verification using PBKDF2.
- Secure authentication workflow.

### 2.2 Members Management
- Add new members.
- View member records.
- Update member information.
- Delete member records.
- Search and filter members.

### 2.3 Trainers Management
- Manage trainer information.
- Manage trainer specializations.
- Assign trainers to members.

### 2.4 Membership & Subscription Management
- Manage membership plans.
- Create and manage subscriptions.
- Track subscription status.
- Check active and expired memberships.

### 2.5 Attendance Management
- Record member attendance.
- View attendance records.
- Track member attendance history.

### 2.6 Workout Plans
- Allow trainers to create workout plans.
- Associate workout plans with assigned members.
- Retrieve active workout plans through the database.
- Display workout plans through the member lookup feature.

### 2.7 Reports & Statistics
- Generate reports using application data.
- Export reports to Excel.
- Display export progress.
- Support cancellation during report export.
- Display statistics visually using **GDI+ custom drawing** ([e.g., bar chart / pie chart / line chart]) on [screen name, e.g., Reports Dashboard].
- Charts are drawn using `System.Drawing` (`Graphics`, `Pen`, `Brush`) in the `Paint` event of [Control or Form name].

### 2.8 TCP Client & Server Module
- Provide network-based member information lookup.
- Allow clients to connect to a remote TCP server.
- Retrieve membership status and active workout plans.
- Support multiple concurrent client connections.
- Display server activity and connection logs.

### 2.9 Database Transactions
- ADO.NET transactions (`SqlTransaction`) are used to guarantee data consistency in operations that modify multiple tables.
- Example: [e.g., creating a subscription and recording its payment / assigning a trainer and creating the workout plan] is executed inside a single transaction.
- On any failure, the transaction is rolled back (`Rollback`) so no partial data is saved; on success it is committed (`Commit`).

### 2.10 User Interface
- Windows Forms screens using [DataGridView, ComboBox, DateTimePicker, TabControl, ...] with event handling and data binding.
- [Mention any advanced features: MDI, Custom Controls, ProgressBar, ...]

---

## 3. Technologies Used

| Technology | Purpose |
|---|---|
| C# | Main programming language |
| .NET 9 | Application framework |
| Windows Forms | Desktop graphical user interface |
| SQL Server | Database management |
| ADO.NET | Database connectivity and operations |
| SqlTransaction | Atomic multi-step database operations |
| GDI+ (System.Drawing) | Custom graphics and statistics visualization |
| TCP/IP | Client-server communication |
| JSON | Network message format |
| Asynchronous Programming | Non-blocking network and database operations |
| Multithreading | Background processing |
| PBKDF2 | Password hashing |
| Excel Export | Report generation |
| Visual Studio | Development environment |

---

## 4. Requirements

### Software Requirements
- Windows 10 or later.
- .NET 9 SDK with Windows Forms support.
- Visual Studio with the .NET desktop development workload (optional).
- SQL Server LocalDB or SQL Server Express.

### Database Requirements
The default connection string targets:

`(localdb)\MSSQLLocalDB`

If another SQL Server instance is used, update the connection string in:

`Data/DatabaseConnection.cs`

### Network Requirements
- TCP port 5055 must be available.
- Allow inbound TCP traffic on the configured port in Windows Firewall when connecting from other computers.
- Client and server computers must be able to communicate over the network.

---

## 5. Build & Run Instructions

### Using PowerShell

Open PowerShell in the repository folder and execute:

```powershell
dotnet restore FitnessCenterManagement.slnx
dotnet build FitnessCenterManagement.slnx
dotnet run --project FitnessCenterManagement.csproj
```

### Using Visual Studio

1. Open `FitnessCenterManagement.slnx`.
2. Restore the required NuGet packages.
3. Set `FitnessCenterManagement` as the startup project.
4. Ensure the database connection is configured correctly.
5. Select **Start** to build and run the application.

---

## 6. Database Setup Instructions

### 6.1 Creating a New Database

1. Start SQL Server LocalDB or SQL Server Express.
2. Open SQL Server Management Studio or Visual Studio SQL Server Object Explorer.
3. Connect to the SQL Server instance.
4. Execute the database creation script:

   `Data/DatabaseDesign/FitnessCenterDB.sql`

5. Execute the seed data script:

   `Data/DatabaseDesign/SeedFitnessCenterDB.sql`

6. Verify the connection string in:

   `Data/DatabaseConnection.cs`

7. Run the application.
8. Create an administrator username and password through the initial setup screen.

### 6.2 Updating an Existing Database

If the database already exists, execute the following migration scripts in order, if they have not already been applied:

1. `Data/DatabaseDesign/MigrateGenderConstraint.sql`
2. `Data/DatabaseDesign/MigrateSubscriptionActiveAndSpecializations.sql`
3. `Data/DatabaseDesign/MigrateTrainerWorkoutPlans.sql`
4. `Data/DatabaseDesign/SeedFitnessCenterDB.sql`

**Important:** Do not execute migration scripts instead of the full database creation script on a new, empty database.

The migration scripts are intended to update an existing database while preserving its records.

---

## 7. TCP Server Startup Instructions

The TCP server starts automatically when the application launches, provided the database connection is available.

### Default Configuration
- Protocol: TCP
- Default Port: `5055`
- Server Address: Available network interfaces.

The server starts before the login screen appears and remains active while users log out and return to the login screen.

### Server Management
Open the **TCP Server** screen to:
- View server activity.
- Monitor client connections and requests.
- Stop the server.
- Restart the server.
- Change the listening port.

The server stops automatically when the application closes.

---

## 8. TCP Client Connection Instructions

### 8.1 Member Lookup from the Login Screen

1. Start the application on the server computer.
2. Ensure the TCP server is active.
3. Select **Check membership / trainer plan** on the login screen.
4. Enter the server IP address.
5. Enter the server port.
6. Enter the member's registered phone number.
7. Select **Check**.

The client sends a TCP request to the server and receives the member's current subscription status and active workout plans.

### 8.2 TCP Client Screen

1. Sign in to the application.
2. Open the **TCP Client** screen.
3. Enter the server address and port.
4. Select **Connect**.
5. Enter the member's registered phone number.
6. Select **Check membership**.

Multiple client windows can connect to the server concurrently.

---

## 9. IP Address & Port Configuration

### Default Port

`5055`

The server screen allows the listening port to be changed. Clients must use the same configured port.

### Connecting on the Same Computer

Use:

`127.0.0.1`

### Connecting from Another Computer

1. Open Command Prompt on the server computer.
2. Execute:

   `ipconfig`

3. Find the server computer's LAN IPv4 address.
4. Enter that IP address in the client application.
5. Ensure inbound TCP traffic is allowed through Windows Firewall.

Example configuration:

| Setting | Value |
|---|---|
| Server IP | 192.168.1.20 |
| Port | 5055 |
| Protocol | TCP |

The example IP address must be replaced with the actual server computer's LAN IPv4 address.

---

## 10. Multithreading & Asynchronous Programming

The application uses asynchronous programming and background processing to improve responsiveness and handle multiple operations efficiently.

### TCP Server
- Accepts incoming client connections asynchronously.
- Handles each accepted client in its own asynchronous task.
- Supports multiple concurrent client requests.

### Database Operations
- Uses asynchronous database operations where applicable.
- Prevents database and network waiting from blocking the Windows Forms UI thread.

### Excel Report Export
- Runs report export on a background worker task.
- Reports progress to the user interface.
- Supports cancellation.

### Password Processing
- PBKDF2 password hashing and verification run on worker tasks.
- Prevents CPU-intensive password processing from freezing the UI.

---

## 11. Network Application Features

### Communication Protocol
- TCP/IP.
- UTF-8 encoded JSON messages.
- Newline-based message framing.

### Request Format
The client sends a `MEMBER_STATUS` request containing the member's registered phone number.

### Response
The server returns:
- Member subscription status.
- Active trainer workout plans.

### Server Features
- Accepts multiple client connections.
- Logs client connections and requests.
- Retrieves current member and workout plan information from SQL Server.
- Processes requests using asynchronous operations.

### Client Features
- Connects to a remote server.
- Sends member lookup requests.
- Receives and displays membership information.
- Supports network lookup without a local database connection when using the dedicated network lookup option.

**Important:** Member and workout plan information is retrieved from the database at request time rather than from static sample data.

---

## 12. Project Structure

The solution is organized into separate components to improve maintainability and code organization.

Main project files include:

- `FitnessCenterManagement.slnx` – Visual Studio solution.
- `FitnessCenterManagement.csproj` – Main project configuration.
- `Data/` – Database connectivity and database-related components.
- `Data/DatabaseDesign/` – SQL database creation, seed, and migration scripts.
- Windows Forms UI components – Application screens and user interface.
- TCP Server and Client components – Network communication functionality.

---

## 13. Exception Handling & Reliability

The application includes error handling for important operations, including:
- Database connection failures.
- Database query and update errors.
- Invalid user input.
- Authentication failures.
- TCP connection failures.
- Client disconnections.
- Network communication errors.
- Background operation failures.

These mechanisms help improve application stability and provide more reliable operation.

---

## 14. Testing Instructions

Before using the application, verify the following:

1. The solution restores and builds successfully.
2. The application starts correctly.
3. Database connectivity works.
4. Member, trainer, subscription, and attendance operations work correctly.
5. Search and filtering return the expected results.
6. Workout plans are stored and retrieved correctly.
7. Reports can be generated and exported.
8. GDI+ charts display correct statistics.
9. Database transactions commit on success and roll back on failure.
10. TCP server starts successfully.
11. TCP clients can connect and retrieve member information.
12. Multiple clients can communicate with the server.
13. Background operations do not freeze the user interface.
14. Errors are handled appropriately.

---

## 15. Project Notes

- The full management application requires a working SQL Server database.
- The default database connection uses SQL Server LocalDB.
- Remote clients require network access to the server computer.
- The default TCP port is 5055.
- Database migration scripts should be executed in the specified order.
- The server starts automatically when the database connection is available.

---

## 16. Conclusion

Fitness Center Management System provides an integrated solution for managing fitness center operations through a Windows Forms desktop application.

By combining C#, .NET 9, SQL Server, ADO.NET, GDI+ visualization, database transactions, TCP networking, and asynchronous programming, the system brings together database management, user interaction, reporting, and remote member information lookup in one application.

**Course:** CS312 – Modern Development Tools  
**Project:** Fitness Center Management System
