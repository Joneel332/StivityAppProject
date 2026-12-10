IF DB_ID('StivityDB') IS NULL
BEGIN
    CREATE DATABASE StivityDB;
END
GO

USE StivityDB;
    GO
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
                        ALTER TABLE ClassSchedules ALTER COLUMN SubjectCode NVARCHAR(50) NULL;
                    IF COL_LENGTH('ClassSchedules', 'Room') IS NOT NULL
                        ALTER TABLE ClassSchedules ALTER COLUMN Room NVARCHAR(50) NULL;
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
                    END