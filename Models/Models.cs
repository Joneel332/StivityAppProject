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
        public DateTime DueDate { get; set; } = DateTime.Today;
        public string Priority { get; set; } = "High";
        public bool IsCompleted { get; set; }
        public string SaveStatus { get; set; } = "Unsaved";
    }

    public class ClassScheduleItem
    {
        public int ScheduleID { get; set; }
        public int StudentID { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public string RoomNumber { get; set; } = string.Empty;
        public string InstructorName { get; set; } = string.Empty;
        public string DayOfWeek { get; set; } = "Monday";
        public string StartTime { get; set; } = "1:00 PM";
        public string EndTime { get; set; } = "2:30 PM";
        public string ColorHex { get; set; } = "#5B131E";
        public string SaveStatus { get; set; } = "Unsaved";
    }

    public class BudgetEntry
    {
        public int BudgetID { get; set; }
        public int StudentID { get; set; }
        public DateTime EntryDate { get; set; } = DateTime.Today;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = "Allowance";
        public decimal Amount { get; set; }
        public string SaveStatus { get; set; } = "Unsaved";

        public string DisplayAmount => Category == "Expenses"
            ? $"-₱{Math.Abs(Amount):#,##0.00}"
            : $"₱{Math.Abs(Amount):#,##0.00}";
    }
}
