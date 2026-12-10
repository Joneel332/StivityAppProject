using System;

namespace Stivity.Models
{
    public class Student
    {
        public int StudentID { get; set; }
        public string StudentNumber { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public decimal WeeklyAllowance { get; set; }
    }

    public class TodoItem
    {
        public int TodoID { get; set; }
        public int StudentID { get; set; }
        public string TaskName { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public string Priority { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public string SaveStatus { get; set; } = string.Empty;
    }

    public class ClassScheduleItem
    {
        public int ScheduleID { get; set; }
        public int StudentID { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public string RoomNumber { get; set; } = string.Empty;
        public string InstructorName { get; set; } = string.Empty;
        public string DayOfWeek { get; set; } = string.Empty;
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string ColorHex { get; set; } = string.Empty;
        public string SaveStatus { get; set; } = string.Empty;
    }

    public class BudgetEntry
    {
        public int BudgetID { get; set; }
        public int StudentID { get; set; }
        public DateTime EntryDate { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string SaveStatus { get; set; } = string.Empty;
    }
}