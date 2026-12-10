# Stivity (Student Productivity Hub)

Stivity is a desktop application built with C#, Avalonia UI (or WinForms, depending on what you finalized), and SQL Server LocalDB. It is designed to help students manage their academic tasks, track their weekly budget, and organize their class schedules in one unified interface.

# Technologies Used
-Language: C# (.NET 8)
-UI Framework: Avalonia UI / WinForms
-Database: SQL Server Express LocalDB
-Data Access: ADO.NET (`Microsoft.Data.SqlClient`)
-Architecture: Repository Pattern (Separation of Concerns)

## How to Run

Step 1: Set up the Database
Before running the application, you must execute the SQL deployment script to create the database and tables.
1. Open your preferred SQL tool (Visual Studio's SQL Server Object Explorer, SSMS, or VS Code's SQL extension).
2. Connect to `(localdb)\MSSQLLocalDB`.
3. Open and Execute the `Data/StivityDB.sql` script. This will create the `StivityDB` database and all required tables.

### Step 2: Run the Application
1. Open a terminal inside the root `Stivity` folder (or open `Stivity.csproj` in Visual Studio).
2. Run the following commands:
   ```bash
   dotnet restore
   dotnet run