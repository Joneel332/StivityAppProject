using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using Stivity.Models;

namespace Stivity.Data
{
    public class StivityRepository
    {
        private static bool _dbInitialized;

        private readonly string _masterConnStr =
            @"Server=(localdb)\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=30;";

        private readonly string _connStr =
            @"Server=(localdb)\MSSQLLocalDB;Database=StivityDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=30;";

        public void EnsureDatabaseExists()
        {
            if (_dbInitialized) return;

            using var conn = new SqlConnection(_masterConnStr);
            conn.Open();

            using (var createDbCmd = new SqlCommand(
                "IF DB_ID('StivityDB') IS NULL CREATE DATABASE StivityDB;", conn))
            {
                createDbCmd.ExecuteNonQuery();
            }

            conn.ChangeDatabase("StivityDB");

            const string initSql = @"
                IF OBJECT_ID('Students', 'U') IS NULL
                BEGIN
                    CREATE TABLE Students (
                        StudentID INT IDENTITY(1,1) PRIMARY KEY,
                        StudentNumber NVARCHAR(20) NOT NULL UNIQUE,
                        FullName NVARCHAR(100) NOT NULL,
                        PasswordHash NVARCHAR(255) NOT NULL,
                        WeeklyAllowance DECIMAL(10, 2) NOT NULL DEFAULT 0
                    );
                END

                IF NOT EXISTS (SELECT 1 FROM Students WHERE StudentNumber = '543210')
                BEGIN
                    INSERT INTO Students (StudentNumber, FullName, PasswordHash)
                    VALUES ('543210', 'Jerryme S. Tohoy', 'stivity123');
                END

                IF OBJECT_ID('TodoItems', 'U') IS NULL
                BEGIN
                    CREATE TABLE TodoItems (
                        TodoID INT IDENTITY(1,1) PRIMARY KEY,
                        StudentID INT NOT NULL,
                        TaskName NVARCHAR(200) NOT NULL,
                        DueDate DATE NOT NULL,
                        Priority NVARCHAR(20) NOT NULL,
                        IsCompleted BIT NOT NULL DEFAULT 0,
                        SaveStatus NVARCHAR(20) NOT NULL DEFAULT 'Saved'
                    );
                END

IF OBJECT_ID('ClassSchedules', 'U') IS NULL
                BEGIN
                    CREATE TABLE ClassSchedules (
                        ScheduleID INT IDENTITY(1,1) PRIMARY KEY,
                        StudentID INT NOT NULL,
                        SubjectName NVARCHAR(120) NOT NULL,
                        RoomNumber NVARCHAR(50) NOT NULL,
                        InstructorName NVARCHAR(100) NULL,
                        DayOfWeek NVARCHAR(20) NOT NULL,
                        StartTime NVARCHAR(20) NOT NULL,
                        EndTime NVARCHAR(20) NOT NULL,
                        ColorHex NVARCHAR(20) NOT NULL DEFAULT '#5B131E',
                        SaveStatus NVARCHAR(20) NOT NULL DEFAULT 'Saved'
                    );
                END
                ELSE
                BEGIN
                    IF COL_LENGTH('ClassSchedules', 'SubjectCode') IS NOT NULL
                        ALTER TABLE ClassSchedules DROP COLUMN SubjectCode;
                    IF COL_LENGTH('ClassSchedules', 'SubjectName') IS NULL
                        ALTER TABLE ClassSchedules ADD SubjectName NVARCHAR(120) NOT NULL DEFAULT '';
                    IF COL_LENGTH('ClassSchedules', 'RoomNumber') IS NULL
                        ALTER TABLE ClassSchedules ADD RoomNumber NVARCHAR(50) NOT NULL DEFAULT '';
                    IF COL_LENGTH('ClassSchedules', 'InstructorName') IS NULL
                        ALTER TABLE ClassSchedules ADD InstructorName NVARCHAR(100) NULL;
                    IF COL_LENGTH('ClassSchedules', 'ColorHex') IS NULL
                        ALTER TABLE ClassSchedules ADD ColorHex NVARCHAR(20) NOT NULL DEFAULT '#5B131E';
                    IF COL_LENGTH('ClassSchedules', 'SaveStatus') IS NULL
                        ALTER TABLE ClassSchedules ADD SaveStatus NVARCHAR(20) NOT NULL DEFAULT 'Saved';
                END
                
                IF OBJECT_ID('BudgetEntries', 'U') IS NULL
                BEGIN
                    CREATE TABLE BudgetEntries (
                        BudgetID INT IDENTITY(1,1) PRIMARY KEY,
                        StudentID INT NOT NULL,
                        EntryDate DATE NOT NULL,
                        Description NVARCHAR(200) NOT NULL,
                        Category NVARCHAR(30) NOT NULL,
                        Amount DECIMAL(10, 2) NOT NULL,
                        SaveStatus NVARCHAR(20) NOT NULL DEFAULT 'Saved'
                    );
                END";

            using var initCmd = new SqlCommand(initSql, conn);
            initCmd.ExecuteNonQuery();

            _dbInitialized = true;
        }

        public Student? Login(string studentNumber, string password)
        {
            EnsureDatabaseExists();

            const string sql = @"
                SELECT StudentID, StudentNumber, FullName, WeeklyAllowance
                FROM Students
                WHERE StudentNumber = @Num AND PasswordHash = @Pass";

            using var conn = new SqlConnection(_connStr);
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Num", studentNumber.Trim());
            cmd.Parameters.AddWithValue("@Pass", password);

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Student
                {
                    StudentID = reader.GetInt32(0),
                    StudentNumber = reader.GetString(1),
                    FullName = reader.GetString(2),
                    WeeklyAllowance = reader.GetDecimal(3)
                };
            }
            return null;
        }

        public bool RegisterStudent(string studentNumber, string fullName, string password)
        {
            EnsureDatabaseExists();

            const string checkSql = "SELECT COUNT(1) FROM Students WHERE StudentNumber = @Num";
            const string insertSql = @"
                INSERT INTO Students (StudentNumber, FullName, PasswordHash)
                VALUES (@Num, @Name, @Pass)";

            using var conn = new SqlConnection(_connStr);
            conn.Open();

            using (var checkCmd = new SqlCommand(checkSql, conn))
            {
                checkCmd.Parameters.AddWithValue("@Num", studentNumber.Trim());
                if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                    return false;
            }

            using var insertCmd = new SqlCommand(insertSql, conn);
            insertCmd.Parameters.AddWithValue("@Num", studentNumber.Trim());
            insertCmd.Parameters.AddWithValue("@Name", fullName.Trim());
            insertCmd.Parameters.AddWithValue("@Pass", password);
            return insertCmd.ExecuteNonQuery() > 0;
        }

        public List<BudgetEntry> GetBudgetEntries(int studentId)
        {
            EnsureDatabaseExists();
            var list = new List<BudgetEntry>();

            const string sql = @"
                SELECT BudgetID, StudentID, EntryDate, Description, Category, Amount, SaveStatus
                FROM BudgetEntries
                WHERE StudentID = @StudentID
                ORDER BY EntryDate DESC, BudgetID DESC";

            using var conn = new SqlConnection(_connStr);
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@StudentID", studentId);

            conn.Open();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new BudgetEntry
                {
                    BudgetID = r.GetInt32(0),
                    StudentID = r.GetInt32(1),
                    EntryDate = r.GetDateTime(2),
                    Description = r.GetString(3),
                    Category = r.GetString(4),
                    Amount = r.GetDecimal(5),
                    SaveStatus = r.GetString(6)
                });
            }
            return list;
        }

        public void SaveBudgetEntries(int studentId, IEnumerable<BudgetEntry> entries)
        {
            EnsureDatabaseExists();
            using var conn = new SqlConnection(_connStr);
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                using (var delCmd = new SqlCommand("DELETE FROM BudgetEntries WHERE StudentID = @StudentID", conn, tx))
                {
                    delCmd.Parameters.AddWithValue("@StudentID", studentId);
                    delCmd.ExecuteNonQuery();
                }

                const string insertSql = @"
                    INSERT INTO BudgetEntries (StudentID, EntryDate, Description, Category, Amount, SaveStatus)
                    VALUES (@StudentID, @EntryDate, @Description, @Category, @Amount, 'Saved')";

                foreach (var item in entries)
                {
                    using var insCmd = new SqlCommand(insertSql, conn, tx);
                    insCmd.Parameters.AddWithValue("@StudentID", studentId);
                    insCmd.Parameters.AddWithValue("@EntryDate", item.EntryDate.Date);
                    insCmd.Parameters.AddWithValue("@Description", item.Description);
                    insCmd.Parameters.AddWithValue("@Category", item.Category);
                    insCmd.Parameters.AddWithValue("@Amount", item.Amount);
                    insCmd.ExecuteNonQuery();
                    item.SaveStatus = "Saved";
                }

                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public List<TodoItem> GetTodoItems(int studentId)
        {
            EnsureDatabaseExists();
            var list = new List<TodoItem>();

            const string sql = @"
                SELECT TodoID, StudentID, TaskName, DueDate, Priority, IsCompleted, SaveStatus
                FROM TodoItems
                WHERE StudentID = @StudentID
                ORDER BY IsCompleted ASC, DueDate ASC, TodoID DESC";

            using var conn = new SqlConnection(_connStr);
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@StudentID", studentId);

            conn.Open();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new TodoItem
                {
                    TodoID = r.GetInt32(0),
                    StudentID = r.GetInt32(1),
                    TaskName = r.GetString(2),
                    DueDate = r.GetDateTime(3),
                    Priority = r.GetString(4),
                    IsCompleted = r.GetBoolean(5),
                    SaveStatus = r.GetString(6)
                });
            }
            return list;
        }

        public void SaveTodoItems(int studentId, IEnumerable<TodoItem> items)
        {
            EnsureDatabaseExists();
            using var conn = new SqlConnection(_connStr);
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                using (var delCmd = new SqlCommand("DELETE FROM TodoItems WHERE StudentID = @StudentID", conn, tx))
                {
                    delCmd.Parameters.AddWithValue("@StudentID", studentId);
                    delCmd.ExecuteNonQuery();
                }

                const string insertSql = @"
                    INSERT INTO TodoItems (StudentID, TaskName, DueDate, Priority, IsCompleted, SaveStatus)
                    VALUES (@StudentID, @TaskName, @DueDate, @Priority, @IsCompleted, 'Saved')";

                foreach (var item in items)
                {
                    using var insCmd = new SqlCommand(insertSql, conn, tx);
                    insCmd.Parameters.AddWithValue("@StudentID", studentId);
                    insCmd.Parameters.AddWithValue("@TaskName", item.TaskName);
                    insCmd.Parameters.AddWithValue("@DueDate", item.DueDate.Date);
                    insCmd.Parameters.AddWithValue("@Priority", item.Priority);
                    insCmd.Parameters.AddWithValue("@IsCompleted", item.IsCompleted);
                    insCmd.ExecuteNonQuery();
                    item.SaveStatus = "Saved";
                }

                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public List<ClassScheduleItem> GetClassSchedules(int studentId)
        {
            EnsureDatabaseExists();
            var list = new List<ClassScheduleItem>();

            const string sql = @"
                SELECT ScheduleID, StudentID, SubjectName, RoomNumber, InstructorName, DayOfWeek, StartTime, EndTime, ColorHex, SaveStatus
                FROM ClassSchedules
                WHERE StudentID = @StudentID
                ORDER BY ScheduleID ASC";

            using var conn = new SqlConnection(_connStr);
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@StudentID", studentId);

            conn.Open();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new ClassScheduleItem
                {
                    ScheduleID = r.GetInt32(0),
                    StudentID = r.GetInt32(1),
                    SubjectName = r.GetString(2),
                    RoomNumber = r.GetString(3),
                    InstructorName = r.IsDBNull(4) ? string.Empty : r.GetString(4),
                    DayOfWeek = r.GetString(5),
                    StartTime = r.GetString(6),
                    EndTime = r.GetString(7),
                    ColorHex = r.GetString(8),
                    SaveStatus = r.GetString(9)
                });
            }
            return list;
        }

        public void SaveClassSchedules(int studentId, IEnumerable<ClassScheduleItem> items)
        {
            EnsureDatabaseExists();
            using var conn = new SqlConnection(_connStr);
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                using (var delCmd = new SqlCommand("DELETE FROM ClassSchedules WHERE StudentID = @StudentID", conn, tx))
                {
                    delCmd.Parameters.AddWithValue("@StudentID", studentId);
                    delCmd.ExecuteNonQuery();
                }

                const string insertSql = @"
                    INSERT INTO ClassSchedules (StudentID, SubjectName, RoomNumber, InstructorName, DayOfWeek, StartTime, EndTime, ColorHex, SaveStatus)
                    VALUES (@StudentID, @SubjectName, @RoomNumber, @InstructorName, @DayOfWeek, @StartTime, @EndTime, @ColorHex, 'Saved')";

                foreach (var item in items)
                {
                    using var insCmd = new SqlCommand(insertSql, conn, tx);
                    insCmd.Parameters.AddWithValue("@StudentID", studentId);
                    insCmd.Parameters.AddWithValue("@SubjectName", item.SubjectName);
                    insCmd.Parameters.AddWithValue("@RoomNumber", item.RoomNumber);
                    insCmd.Parameters.AddWithValue("@InstructorName", item.InstructorName);
                    insCmd.Parameters.AddWithValue("@DayOfWeek", item.DayOfWeek);
                    insCmd.Parameters.AddWithValue("@StartTime", item.StartTime);
                    insCmd.Parameters.AddWithValue("@EndTime", item.EndTime);
                    insCmd.Parameters.AddWithValue("@ColorHex", item.ColorHex);
                    insCmd.ExecuteNonQuery();
                    item.SaveStatus = "Saved";
                }

                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
    }
}
