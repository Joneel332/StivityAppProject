using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Stivity.Data;
using Stivity.Models;

namespace Stivity.Views
{
    public partial class MainHubWindow : Window
    {
        private readonly Student _student;
        private readonly StivityRepository _repo = new();

        private readonly ObservableCollection<BudgetEntry> _budgetList = new();
        private readonly ObservableCollection<TodoItem> _todoList = new();
        private readonly ObservableCollection<ClassScheduleItem> _scheduleList = new();

        private string _activeFeature = "None";
        private bool _isFormattingAmount;
        private string _selectedColorHex = "#460D14";
        private ClassScheduleItem? _selectedScheduleItem;

        private static readonly string[] TimeSlots =
        {
            "7:00 AM", "8:00 AM", "9:00 AM", "10:00 AM", "11:00 AM",
            "12:00 PM", "1:00 PM", "2:00 PM", "3:00 PM", "4:00 PM", "5:00 PM"
        };

        private static readonly string[] DaysOfWeekOrder =
        {
            "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"
        };

        public MainHubWindow() : this(new Student { StudentID = 1, StudentNumber = "543210", FullName = "Jerryme S. Tohoy" })
        {
        }

        public MainHubWindow(Student student)
        {
            _student = student;
            InitializeComponent();

            TxtWelcomeName.Text = $"Welcome, {_student.FullName}";
            TxtWelcomeId.Text = $"Student ID: {_student.StudentNumber}";

            TxtBudgetDate.Text = "11/18/2026";
            DpTodoDue.SelectedDate = DateTimeOffset.Now;

            GridBudget.ItemsSource = _budgetList;
            GridTodo.ItemsSource = _todoList;

            LoadFavoriteColors();
            LoadAllStudentData();
        }

        private void LoadAllStudentData()
        {
            _budgetList.Clear();
            var dbBudgets = _repo.GetBudgetEntries(_student.StudentID);
            if (dbBudgets.Count == 0)
            {
                dbBudgets = new List<BudgetEntry>
                {
                    new() { StudentID = _student.StudentID, EntryDate = new DateTime(2026, 11, 18), Description = "Weekly Allowance", Category = "Allowance", Amount = 3000.00m, SaveStatus = "Saved" },
                    new() { StudentID = _student.StudentID, EntryDate = new DateTime(2026, 11, 18), Description = "School Supplies", Category = "Expenses", Amount = 350.00m, SaveStatus = "Saved" },
                    new() { StudentID = _student.StudentID, EntryDate = new DateTime(2026, 11, 18), Description = "Lunch", Category = "Expenses", Amount = 200.00m, SaveStatus = "Saved" }
                };
            }
            foreach (var b in dbBudgets)
                _budgetList.Add(b);
            RecalculateBudgetTotals();

            _todoList.Clear();
            foreach (var t in _repo.GetTodoItems(_student.StudentID))
                _todoList.Add(t);

            _scheduleList.Clear();
            var dbSchedules = _repo.GetClassSchedules(_student.StudentID);
            if (dbSchedules.Count == 0)
            {
                dbSchedules = new List<ClassScheduleItem>
                {
                    new() { StudentID = _student.StudentID, SubjectName = "OOD", RoomNumber = "Room 402", InstructorName = "Prof. Santos", DayOfWeek = "Monday", StartTime = "1:00 PM", EndTime = "2:30 PM", ColorHex = "#460D14", SaveStatus = "Saved" },
                    new() { StudentID = _student.StudentID, SubjectName = "Calculus 1", RoomNumber = "Room 205", InstructorName = "Dr. Cruz", DayOfWeek = "Tuesday", StartTime = "9:00 AM", EndTime = "10:30 AM", ColorHex = "#213555", SaveStatus = "Saved" },
                    new() { StudentID = _student.StudentID, SubjectName = "Calculus 1", RoomNumber = "Room 205", InstructorName = "Dr. Cruz", DayOfWeek = "Thursday", StartTime = "9:00 AM", EndTime = "10:30 AM", ColorHex = "#213555", SaveStatus = "Saved" },
                    new() { StudentID = _student.StudentID, SubjectName = "CS 26 Lab", RoomNumber = "CompLab 2", InstructorName = "Sir Al", DayOfWeek = "Wednesday", StartTime = "3:00 PM", EndTime = "5:30 PM", ColorHex = "#C8A03B", SaveStatus = "Saved" },
                    new() { StudentID = _student.StudentID, SubjectName = "English", RoomNumber = "Room 301", InstructorName = "Ms. Reyes", DayOfWeek = "Friday", StartTime = "11:00 AM", EndTime = "12:30 PM", ColorHex = "#3B7A47", SaveStatus = "Saved" }
                };
            }

            foreach (var s in dbSchedules)
                _scheduleList.Add(s);

            RenderWeeklyTimetable();
            UpdateCurrentClassBanner();
        }

        private void SetActiveHubCard(Border activeCard)
        {
            var cards = new[] { CardTodo, CardSchedule, CardBudget };
            foreach (var card in cards)
            {
                bool isSelected = ReferenceEquals(card, activeCard);
                if (isSelected)
                {
                    if (!card.Classes.Contains("ActiveGlow"))
                        card.Classes.Add("ActiveGlow");
                    card.ZIndex = 2;
                }
                else
                {
                    card.Classes.Remove("ActiveGlow");
                    card.ZIndex = 0;
                }
            }
        }

        private void HubCard_PointerEntered(object? sender, PointerEventArgs e)
        {
            if (sender is Border border)
            {
                SetActiveHubCard(border);
            }
        }

        private void HubCard_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (sender is Border border)
            {
                SetActiveHubCard(border);
            }
        }

        private void FeatureCard_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            // Workspace card click handler
        }

        private void OpenFeature(string featureName)
        {
            _activeFeature = featureName;
            HubView.IsVisible = false;
            FeatureHost.IsVisible = true;

            BudgetPanel.IsVisible = featureName == "Budget";
            TodoPanel.IsVisible = featureName == "Todo";
            SchedulePanel.IsVisible = featureName == "Schedule";

            TxtFeatureTitle.Text = featureName switch
            {
                "Budget" => "Budget Tracker",
                "Todo" => "To-Do List",
                "Schedule" => "Dynamic Class Schedule",
                _ => "Stivity"
            };

            if (featureName == "Schedule")
            {
                RenderWeeklyTimetable();
                UpdateCurrentClassBanner();
            }
        }

        private void BtnOpenBudget_Click(object? sender, RoutedEventArgs e) => OpenFeature("Budget");
        private void BtnOpenTodo_Click(object? sender, RoutedEventArgs e) => OpenFeature("Todo");
        private void BtnOpenSchedule_Click(object? sender, RoutedEventArgs e) => OpenFeature("Schedule");

        private void BtnBackToHub_Click(object? sender, RoutedEventArgs e)
        {
            FeatureHost.IsVisible = false;
            HubView.IsVisible = true;
            _activeFeature = "None";
        }

        private void BtnLogout_Click(object? sender, RoutedEventArgs e)
        {
            var login = new LoginWindow();
            login.Show();
            Close();
        }

        // ---------------- BUDGET TRACKER ----------------
        private DateTime ParseBudgetDateInput()
        {
            string raw = (TxtBudgetDate.Text ?? string.Empty).Trim();
            if (DateTime.TryParseExact(raw, new[] { "MM/dd/yyyy", "M/d/yyyy", "MM-dd-yyyy", "yyyy-MM-dd" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact))
            {
                return exact.Date;
            }
            if (DateTime.TryParse(raw, out var parsed))
            {
                return parsed.Date;
            }
            return new DateTime(2026, 11, 18);
        }

        private void TxtBudgetAmount_GotFocus(object? sender, GotFocusEventArgs e)
        {
            if (TxtBudgetAmount.Text == "0.00" || TxtBudgetAmount.Text == "₱ 0.00" || TxtBudgetAmount.Text == "₱0.00")
            {
                _isFormattingAmount = true;
                TxtBudgetAmount.Text = string.Empty;
                _isFormattingAmount = false;
            }
        }

        private void TxtBudgetAmount_LostFocus(object? sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtBudgetAmount.Text))
            {
                _isFormattingAmount = true;
                TxtBudgetAmount.Text = "0.00";
                _isFormattingAmount = false;
            }
        }

        private void TxtBudgetAmount_TextChanged(object? sender, TextChangedEventArgs e)
        {
            if (_isFormattingAmount) return;

            string raw = (TxtBudgetAmount.Text ?? string.Empty).Replace("₱", "").Trim();
            bool seenDot = false;
            var filtered = new System.Text.StringBuilder();

            foreach (char ch in raw)
            {
                if (char.IsDigit(ch))
                {
                    filtered.Append(ch);
                }
                else if (ch == '.' && !seenDot)
                {
                    seenDot = true;
                    filtered.Append(ch);
                }
            }

            string clean = filtered.ToString();
            if (clean != raw)
            {
                _isFormattingAmount = true;
                TxtBudgetAmount.Text = clean;
                TxtBudgetAmount.CaretIndex = clean.Length;
                _isFormattingAmount = false;
            }
        }

        private bool TryParseBudgetAmount(out decimal amount)
        {
            string clean = (TxtBudgetAmount.Text ?? string.Empty).Replace("₱", "").Trim();
            return decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out amount) && amount > 0;
        }

        private string SelectedCategory =>
            (CmbBudgetCategory.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Allowance";

        private async void BtnBudgetAdd_Click(object? sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtBudgetDesc.Text) || !TryParseBudgetAmount(out decimal amount))
            {
                await DialogHelper.ShowMessage(this, "Invalid Entry", "Enter a valid description and positive amount.");
                return;
            }

            _budgetList.Add(new BudgetEntry
            {
                StudentID = _student.StudentID,
                EntryDate = ParseBudgetDateInput(),
                Description = TxtBudgetDesc.Text.Trim(),
                Category = SelectedCategory,
                Amount = amount,
                SaveStatus = "Unsaved"
            });

            RecalculateBudgetTotals();
            BtnBudgetClear_Click(sender, e);
        }

        private async void BtnBudgetUpdate_Click(object? sender, RoutedEventArgs e)
        {
            if (GridBudget.SelectedItem is not BudgetEntry selected) return;
            if (string.IsNullOrWhiteSpace(TxtBudgetDesc.Text) || !TryParseBudgetAmount(out decimal amount))
            {
                await DialogHelper.ShowMessage(this, "Invalid Entry", "Enter a valid description and positive amount.");
                return;
            }

            selected.Description = TxtBudgetDesc.Text.Trim();
            selected.Amount = amount;
            selected.Category = SelectedCategory;
            selected.EntryDate = ParseBudgetDateInput();
            selected.SaveStatus = "Unsaved";

            GridBudget.ItemsSource = null;
            GridBudget.ItemsSource = _budgetList;
            RecalculateBudgetTotals();
        }

        private void BtnBudgetDelete_Click(object? sender, RoutedEventArgs e)
        {
            if (GridBudget.SelectedItem is BudgetEntry selected)
            {
                _budgetList.Remove(selected);
                RecalculateBudgetTotals();
                BtnBudgetClear_Click(sender, e);
            }
        }

        private void BtnBudgetClear_Click(object? sender, RoutedEventArgs e)
        {
            TxtBudgetDesc.Text = string.Empty;
            TxtBudgetAmount.Text = "0.00";
            CmbBudgetCategory.SelectedIndex = 0;
            TxtBudgetDate.Text = "11/18/2026";
            GridBudget.SelectedItem = null;
            BtnBudgetUpdate.IsEnabled = false;
            BtnBudgetAdd.IsEnabled = true;
        }

        private void GridBudget_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (GridBudget.SelectedItem is BudgetEntry row)
            {
                TxtBudgetDesc.Text = row.Description;
                TxtBudgetAmount.Text = row.Amount.ToString("0.00", CultureInfo.InvariantCulture);
                CmbBudgetCategory.SelectedIndex = row.Category == "Expenses" ? 1 : 0;
                TxtBudgetDate.Text = row.EntryDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
                BtnBudgetUpdate.IsEnabled = true;
            }
            else
            {
                BtnBudgetUpdate.IsEnabled = false;
            }
        }

        private void RecalculateBudgetTotals()
        {
            decimal allowance = _budgetList.Where(x => x.Category == "Allowance").Sum(x => x.Amount);
            decimal expenses = _budgetList.Where(x => x.Category == "Expenses").Sum(x => x.Amount);
            decimal remaining = allowance - expenses;

            TxtTotalAllowance.Text = $"Total Allowance: ₱{allowance:#,##0.00}";
            TxtTotalExpenses.Text = $"Total Expenses: ₱{expenses:#,##0.00}";
            TxtRemainingAllowance.Text = $"Remaining Allowance: ₱{remaining:#,##0.00}";
        }

        // ---------------- TO-DO LIST ----------------
        private async void BtnTodoAdd_Click(object? sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtTodoName.Text))
            {
                await DialogHelper.ShowMessage(this, "Missing Task", "Please enter a task name.");
                return;
            }

            string priority = (CmbTodoPriority.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "High";
            _todoList.Insert(0, new TodoItem
            {
                StudentID = _student.StudentID,
                TaskName = TxtTodoName.Text.Trim(),
                DueDate = DpTodoDue.SelectedDate?.DateTime ?? DateTime.Today,
                Priority = priority,
                IsCompleted = ChkTodoDone.IsChecked == true,
                SaveStatus = "Unsaved"
            });

            BtnTodoClear_Click(sender, e);
        }

        private void BtnTodoUpdate_Click(object? sender, RoutedEventArgs e)
        {
            if (GridTodo.SelectedItem is not TodoItem row || string.IsNullOrWhiteSpace(TxtTodoName.Text)) return;

            row.TaskName = TxtTodoName.Text.Trim();
            row.DueDate = DpTodoDue.SelectedDate?.DateTime ?? DateTime.Today;
            row.Priority = (CmbTodoPriority.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "High";
            row.IsCompleted = ChkTodoDone.IsChecked == true;
            row.SaveStatus = "Unsaved";

            GridTodo.ItemsSource = null;
            GridTodo.ItemsSource = _todoList;
        }

        private void BtnTodoDelete_Click(object? sender, RoutedEventArgs e)
        {
            if (GridTodo.SelectedItem is TodoItem row)
                _todoList.Remove(row);
        }

        private void BtnTodoClear_Click(object? sender, RoutedEventArgs e)
        {
            TxtTodoName.Text = string.Empty;
            DpTodoDue.SelectedDate = DateTimeOffset.Now;
            CmbTodoPriority.SelectedIndex = 0;
            ChkTodoDone.IsChecked = false;
            GridTodo.SelectedItem = null;
            BtnTodoUpdate.IsEnabled = false;
        }

        private void GridTodo_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (GridTodo.SelectedItem is TodoItem row)
            {
                TxtTodoName.Text = row.TaskName;
                DpTodoDue.SelectedDate = new DateTimeOffset(row.DueDate);
                CmbTodoPriority.SelectedIndex = row.Priority switch { "Medium" => 1, "Low" => 2, _ => 0 };
                ChkTodoDone.IsChecked = row.IsCompleted;
                BtnTodoUpdate.IsEnabled = true;
            }
            else
            {
                BtnTodoUpdate.IsEnabled = false;
            }
        }

        private void BtnTodoFilterAll_Click(object? sender, RoutedEventArgs e) => GridTodo.ItemsSource = _todoList;
        private void BtnTodoFilterPending_Click(object? sender, RoutedEventArgs e) => GridTodo.ItemsSource = _todoList.Where(x => !x.IsCompleted).ToList();
        private void BtnTodoFilterCompleted_Click(object? sender, RoutedEventArgs e) => GridTodo.ItemsSource = _todoList.Where(x => x.IsCompleted).ToList();

        // ---------------- DYNAMIC CLASS SCHEDULE (TIMETABLE GRID & FAVORITE COLORS) ----------------
        private readonly List<string> _favoriteColors = new();
        private bool _isUpdatingColorControls;

        private string FavoriteColorsFilePath =>
            System.IO.Path.Combine(AppContext.BaseDirectory, $"favorite_colors_{_student.StudentID}.txt");

        private void LoadFavoriteColors()
        {
            _favoriteColors.Clear();
            try
            {
                if (System.IO.File.Exists(FavoriteColorsFilePath))
                {
                    foreach (var line in System.IO.File.ReadAllLines(FavoriteColorsFilePath))
                    {
                        var hex = line.Trim();
                        if (IsValidHexColor(hex) && !_favoriteColors.Contains(hex, StringComparer.OrdinalIgnoreCase))
                        {
                            _favoriteColors.Add(hex.ToUpperInvariant());
                        }
                    }
                }
            }
            catch
            {
                // Ignore local preference read errors
            }
            RebuildFavoriteSwatchButtons();
        }

        private void SaveFavoriteColorsToDisk()
        {
            try
            {
                System.IO.File.WriteAllLines(FavoriteColorsFilePath, _favoriteColors);
            }
            catch
            {
                // Ignore local preference write errors
            }
        }

        private void RebuildFavoriteSwatchButtons()
        {
            // Remove previously generated dynamic favorite buttons (keep the 5 built-in + BtnCustomColorToggle)
            var toRemove = ColorSwatchesPanel.Children
                .OfType<Button>()
                .Where(b => b.Classes.Contains("FavoriteColorBtn"))
                .ToList();

            foreach (var btn in toRemove)
                ColorSwatchesPanel.Children.Remove(btn);

            int insertIdx = ColorSwatchesPanel.Children.IndexOf(BtnCustomColorToggle);
            if (insertIdx < 0) insertIdx = ColorSwatchesPanel.Children.Count;

            foreach (var hex in _favoriteColors)
            {
                var favBtn = new Button
                {
                    Width = 30,
                    Height = 30,
                    CornerRadius = new CornerRadius(15),
                    Padding = new Thickness(0),
                    Margin = new Thickness(0, 0, 8, 4),
                    Background = Brush.Parse(hex),
                    Foreground = GetReadableForeground(hex),
                    FontWeight = FontWeight.Bold,
                    HorizontalContentAlignment = HorizontalAlignment.Center,
                    VerticalContentAlignment = VerticalAlignment.Center,
                    Tag = hex
                };
                favBtn.Classes.Add("FavoriteColorBtn");
                ToolTip.SetTip(favBtn, $"Favorite ({hex}) — Right-click to remove");
                favBtn.Click += BtnSubjectColor_Click;
                favBtn.PointerPressed += (_, args) =>
                {
                    if (args.GetCurrentPoint(favBtn).Properties.IsRightButtonPressed)
                    {
                        _favoriteColors.Remove(hex);
                        SaveFavoriteColorsToDisk();
                        RebuildFavoriteSwatchButtons();
                        SetSelectedColorHex(_selectedColorHex);
                    }
                };

                ColorSwatchesPanel.Children.Insert(insertIdx++, favBtn);
            }
        }

        private static bool IsValidHexColor(string? hex)
        {
            if (string.IsNullOrWhiteSpace(hex) || hex.Length != 7 || hex[0] != '#')
                return false;
            for (int i = 1; i < 7; i++)
            {
                char c = hex[i];
                bool isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!isHex) return false;
            }
            return true;
        }

        private static IBrush GetReadableForeground(string hex)
        {
            if (!IsValidHexColor(hex)) return Brushes.White;
            int r = Convert.ToInt32(hex.Substring(1, 2), 16);
            int g = Convert.ToInt32(hex.Substring(3, 2), 16);
            int b = Convert.ToInt32(hex.Substring(5, 2), 16);
            double luminance = (0.299 * r + 0.587 * g + 0.114 * b);
            return luminance > 175 ? Brush.Parse("#1A1A1A") : Brushes.White;
        }

        private void BtnSubjectColor_Click(object? sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string hex)
            {
                SetSelectedColorHex(hex);
            }
        }

        private void BtnCustomColorToggle_Click(object? sender, RoutedEventArgs e)
        {
            CustomColorPanel.IsVisible = !CustomColorPanel.IsVisible;
            if (CustomColorPanel.IsVisible)
            {
                SyncSlidersFromHex(_selectedColorHex);
            }
        }

        private void RgbSlider_ValueChanged(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            if (_isUpdatingColorControls) return;

            byte r = (byte)Math.Round(SliderR.Value);
            byte g = (byte)Math.Round(SliderG.Value);
            byte b = (byte)Math.Round(SliderB.Value);

            TxtValR.Text = r.ToString();
            TxtValG.Text = g.ToString();
            TxtValB.Text = b.ToString();

            string hex = $"#{r:X2}{g:X2}{b:X2}";
            _isUpdatingColorControls = true;
            TxtCustomHex.Text = hex;
            CustomColorPreview.Background = Brush.Parse(hex);
            _isUpdatingColorControls = false;

            SetSelectedColorHex(hex, syncCustomControls: false);
        }

        private void TxtCustomHex_TextChanged(object? sender, TextChangedEventArgs e)
        {
            if (_isUpdatingColorControls) return;

            string raw = (TxtCustomHex.Text ?? string.Empty).Trim();
            if (!raw.StartsWith("#") && raw.Length == 6)
                raw = "#" + raw;

            if (IsValidHexColor(raw))
            {
                string upper = raw.ToUpperInvariant();
                SyncSlidersFromHex(upper);
                SetSelectedColorHex(upper, syncCustomControls: false);
            }
        }

        private void SyncSlidersFromHex(string hex)
        {
            if (!IsValidHexColor(hex)) return;
            _isUpdatingColorControls = true;
            byte r = Convert.ToByte(hex.Substring(1, 2), 16);
            byte g = Convert.ToByte(hex.Substring(3, 2), 16);
            byte b = Convert.ToByte(hex.Substring(5, 2), 16);

            SliderR.Value = r;
            SliderG.Value = g;
            SliderB.Value = b;
            TxtValR.Text = r.ToString();
            TxtValG.Text = g.ToString();
            TxtValB.Text = b.ToString();
            TxtCustomHex.Text = hex.ToUpperInvariant();
            CustomColorPreview.Background = Brush.Parse(hex);
            _isUpdatingColorControls = false;
        }

        private async void BtnSaveFavoriteColor_Click(object? sender, RoutedEventArgs e)
        {
            string hex = (TxtCustomHex.Text ?? string.Empty).Trim();
            if (!hex.StartsWith("#") && hex.Length == 6)
                hex = "#" + hex;

            if (!IsValidHexColor(hex))
            {
                await DialogHelper.ShowMessage(this, "Invalid Hex Color", "Enter a valid 6-digit hex color (e.g., #7B2CBF).");
                return;
            }

            hex = hex.ToUpperInvariant();

            var builtIns = new[] { "#460D14", "#C8A03B", "#213555", "#3B7A47", "#6A6F85" };
            if (!builtIns.Contains(hex, StringComparer.OrdinalIgnoreCase) &&
                !_favoriteColors.Contains(hex, StringComparer.OrdinalIgnoreCase))
            {
                _favoriteColors.Add(hex);
                SaveFavoriteColorsToDisk();
                RebuildFavoriteSwatchButtons();
            }

            SetSelectedColorHex(hex);
        }

        private void SetSelectedColorHex(string hex, bool syncCustomControls = true)
        {
            if (!IsValidHexColor(hex)) hex = "#460D14";
            _selectedColorHex = hex.ToUpperInvariant();
            TxtActiveColorHex.Text = _selectedColorHex;

            bool matchedSwatch = false;
            foreach (var child in ColorSwatchesPanel.Children)
            {
                if (child is Button b && !ReferenceEquals(b, BtnCustomColorToggle) && b.Tag is string tagHex)
                {
                    bool active = string.Equals(tagHex, _selectedColorHex, StringComparison.OrdinalIgnoreCase);
                    if (active) matchedSwatch = true;
                    b.Content = active ? "✓" : string.Empty;
                    b.Foreground = GetReadableForeground(tagHex);
                    b.BorderBrush = active ? Brushes.Black : Brushes.Transparent;
                    b.BorderThickness = active ? new Thickness(2) : new Thickness(0);
                }
            }

            if (!matchedSwatch)
            {
                BtnCustomColorToggle.Background = Brush.Parse(_selectedColorHex);
                BtnCustomColorToggle.Foreground = GetReadableForeground(_selectedColorHex);
                BtnCustomColorToggle.Content = "✓";
                BtnCustomColorToggle.BorderBrush = Brushes.Black;
                BtnCustomColorToggle.BorderThickness = new Thickness(2);
            }
            else
            {
                BtnCustomColorToggle.Background = Brush.Parse("#F4F5F7");
                BtnCustomColorToggle.Foreground = Brush.Parse("#2B3036");
                BtnCustomColorToggle.Content = "+";
                BtnCustomColorToggle.BorderBrush = Brush.Parse("#9AA1A9");
                BtnCustomColorToggle.BorderThickness = new Thickness(1.3);
            }

            if (syncCustomControls && CustomColorPanel.IsVisible)
            {
                SyncSlidersFromHex(_selectedColorHex);
            }
        }

        private static string GetComboText(ComboBox combo, string fallback)
        {
            return (combo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? fallback;
        }

        private static void SelectComboByText(ComboBox combo, string text)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (combo.Items[i] is ComboBoxItem item &&
                    string.Equals(item.Content?.ToString(), text, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
            combo.SelectedIndex = 0;
        }

        private async void BtnSchedAdd_Click(object? sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtSchedSubject.Text) || string.IsNullOrWhiteSpace(TxtSchedRoom.Text))
            {
                await DialogHelper.ShowMessage(this, "Missing Info", "Enter subject name and room number.");
                return;
            }

            _scheduleList.Add(new ClassScheduleItem
            {
                StudentID = _student.StudentID,
                SubjectName = TxtSchedSubject.Text.Trim(),
                RoomNumber = TxtSchedRoom.Text.Trim(),
                InstructorName = TxtSchedInstructor.Text?.Trim() ?? string.Empty,
                DayOfWeek = GetComboText(CmbSchedDay, "Monday"),
                StartTime = GetComboText(CmbSchedStart, "1:00 PM"),
                EndTime = GetComboText(CmbSchedEnd, "2:30 PM"),
                ColorHex = _selectedColorHex,
                SaveStatus = "Unsaved"
            });

            RenderWeeklyTimetable();
            UpdateCurrentClassBanner();
            BtnSchedClear_Click(sender, e);
        }

        private void BtnSchedUpdate_Click(object? sender, RoutedEventArgs e)
        {
            if (_selectedScheduleItem == null) return;

            _selectedScheduleItem.SubjectName = TxtSchedSubject.Text?.Trim() ?? _selectedScheduleItem.SubjectName;
            _selectedScheduleItem.RoomNumber = TxtSchedRoom.Text?.Trim() ?? _selectedScheduleItem.RoomNumber;
            _selectedScheduleItem.InstructorName = TxtSchedInstructor.Text?.Trim() ?? string.Empty;
            _selectedScheduleItem.DayOfWeek = GetComboText(CmbSchedDay, _selectedScheduleItem.DayOfWeek);
            _selectedScheduleItem.StartTime = GetComboText(CmbSchedStart, _selectedScheduleItem.StartTime);
            _selectedScheduleItem.EndTime = GetComboText(CmbSchedEnd, _selectedScheduleItem.EndTime);
            _selectedScheduleItem.ColorHex = _selectedColorHex;
            _selectedScheduleItem.SaveStatus = "Unsaved";

            RenderWeeklyTimetable();
            UpdateCurrentClassBanner();
            BtnSchedClear_Click(sender, e);
        }

        private void BtnSchedDelete_Click(object? sender, RoutedEventArgs e)
        {
            if (_selectedScheduleItem != null)
            {
                _scheduleList.Remove(_selectedScheduleItem);
                RenderWeeklyTimetable();
                UpdateCurrentClassBanner();
                BtnSchedClear_Click(sender, e);
            }
        }

        private void BtnSchedClear_Click(object? sender, RoutedEventArgs e)
        {
            TxtSchedSubject.Text = string.Empty;
            TxtSchedRoom.Text = string.Empty;
            TxtSchedInstructor.Text = string.Empty;
            CmbSchedDay.SelectedIndex = 0;
            SelectComboByText(CmbSchedStart, "1:00 PM");
            SelectComboByText(CmbSchedEnd, "2:30 PM");
            SetSelectedColorHex("#460D14");
            _selectedScheduleItem = null;
            BtnSchedUpdate.IsEnabled = false;
            RenderWeeklyTimetable();
        }

        private void SelectScheduleForEdit(ClassScheduleItem item)
        {
            _selectedScheduleItem = item;
            TxtSchedSubject.Text = item.SubjectName;
            TxtSchedRoom.Text = item.RoomNumber;
            TxtSchedInstructor.Text = item.InstructorName;
            SelectComboByText(CmbSchedDay, item.DayOfWeek);
            SelectComboByText(CmbSchedStart, item.StartTime);
            SelectComboByText(CmbSchedEnd, item.EndTime);
            SetSelectedColorHex(string.IsNullOrWhiteSpace(item.ColorHex) ? "#460D14" : item.ColorHex);
            BtnSchedUpdate.IsEnabled = true;
            RenderWeeklyTimetable();
        }

        private void RenderWeeklyTimetable()
        {
            // Keep first 6 header borders (row 0), rebuild cells & class blocks
            while (TimetableGrid.Children.Count > 6)
            {
                TimetableGrid.Children.RemoveAt(TimetableGrid.Children.Count - 1);
            }

            for (int r = 0; r < TimeSlots.Length; r++)
            {
                int gridRow = r + 1;
                var rowBg = r % 2 == 1 ? Brush.Parse("#EEF1F4") : Brushes.White;

                // Time label cell
                var timeCell = new Border
                {
                    Background = rowBg,
                    BorderBrush = Brush.Parse("#D8DEE4"),
                    BorderThickness = new Thickness(0, 1, 1, 0),
                    Child = new TextBlock
                    {
                        Text = TimeSlots[r],
                        FontSize = 12,
                        FontWeight = FontWeight.SemiBold,
                        Foreground = Brush.Parse("#2B3036"),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Grid.SetRow(timeCell, gridRow);
                Grid.SetColumn(timeCell, 0);
                TimetableGrid.Children.Add(timeCell);

                // 5 weekday empty slot cells
                for (int c = 1; c <= 5; c++)
                {
                    var slotCell = new Border
                    {
                        Background = rowBg,
                        BorderBrush = Brush.Parse("#D8DEE4"),
                        BorderThickness = new Thickness(0, 1, c < 5 ? 1 : 0, 0)
                    };
                    Grid.SetRow(slotCell, gridRow);
                    Grid.SetColumn(slotCell, c);
                    TimetableGrid.Children.Add(slotCell);
                }
            }

            var currentMatch = GetCurrentOrFeaturedClass();

            foreach (var item in _scheduleList)
            {
                int dayIdx = Array.FindIndex(DaysOfWeekOrder, d => d.Equals(item.DayOfWeek, StringComparison.OrdinalIgnoreCase));
                if (dayIdx < 0) continue;

                int startRow = ResolveSlotIndex(item.StartTime);
                int endRow = ResolveEndSlotIndex(item.EndTime, startRow);
                int rowSpan = Math.Max(1, endRow - startRow + 1);

                bool isNow = ReferenceEquals(item, currentMatch);
                bool isSelected = ReferenceEquals(item, _selectedScheduleItem);

                IBrush cardBg;
                try
                {
                    cardBg = Brush.Parse(string.IsNullOrWhiteSpace(item.ColorHex) ? "#460D14" : item.ColorHex);
                }
                catch
                {
                    cardBg = Brush.Parse("#460D14");
                }

                var headerPanel = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
                var blockTextBrush = GetReadableForeground(string.IsNullOrWhiteSpace(item.ColorHex) ? "#460D14" : item.ColorHex);
                var subjText = new TextBlock
                {
                    Text = item.SubjectName,
                    FontSize = 13,
                    FontWeight = FontWeight.Bold,
                    Foreground = blockTextBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(subjText, 0);
                headerPanel.Children.Add(subjText);

                if (isNow)
                {
                    var nowBadge = new Border
                    {
                        Background = Brush.Parse("#E3B448"),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(6, 1),
                        Margin = new Thickness(4, 0, 0, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                        Child = new TextBlock
                        {
                            Text = "NOW",
                            FontSize = 9.5,
                            FontWeight = FontWeight.Bold,
                            Foreground = Brush.Parse("#2B1A04")
                        }
                    };
                    Grid.SetColumn(nowBadge, 1);
                    headerPanel.Children.Add(nowBadge);
                }

                var stack = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Spacing = 1,
                    Children =
                    {
                        headerPanel,
                        new TextBlock
                        {
                            Text = item.RoomNumber,
                            FontSize = 11.5,
                            Foreground = Brush.Parse("#F1F3F5"),
                            HorizontalAlignment = HorizontalAlignment.Center
                        }
                    }
                };

                if (!string.IsNullOrWhiteSpace(item.InstructorName))
                {
                    stack.Children.Add(new TextBlock
                    {
                        Text = item.InstructorName,
                        FontSize = 10.5,
                        Foreground = Brush.Parse("#DCE2E8"),
                        HorizontalAlignment = HorizontalAlignment.Center
                    });
                }

                var blockBorder = new Border
                {
                    Background = cardBg,
                    CornerRadius = new CornerRadius(10),
                    Margin = new Thickness(4, 3),
                    Padding = new Thickness(6, 4),
                    BorderBrush = isSelected ? Brush.Parse("#FFD166") : (isNow ? Brush.Parse("#E3B448") : Brushes.Transparent),
                    BorderThickness = isSelected || isNow ? new Thickness(2) : new Thickness(0),
                    Cursor = new Cursor(StandardCursorType.Hand),
                    Child = stack
                };

                var capturedItem = item;
                blockBorder.PointerPressed += (_, _) => SelectScheduleForEdit(capturedItem);

                Grid.SetRow(blockBorder, startRow + 1);
                Grid.SetRowSpan(blockBorder, Math.Min(rowSpan, TimeSlots.Length - startRow));
                Grid.SetColumn(blockBorder, dayIdx + 1);
                TimetableGrid.Children.Add(blockBorder);
            }
        }

        private static int ResolveSlotIndex(string timeStr)
        {
            if (DateTime.TryParse(timeStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                int hour = dt.Hour;
                if (hour <= 7) return 0;
                if (hour >= 17) return 10;
                return hour - 7;
            }
            return 6; // 1:00 PM fallback
        }

        private static int ResolveEndSlotIndex(string endTimeStr, int startIdx)
        {
            if (DateTime.TryParse(endTimeStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                int endHour = dt.Minute > 0 ? dt.Hour : dt.Hour - 1;
                int idx = Math.Clamp(endHour - 7, startIdx, 10);
                return idx;
            }
            return Math.Min(startIdx + 1, 10);
        }

        private ClassScheduleItem? GetCurrentOrFeaturedClass()
        {
            var ood = _scheduleList.FirstOrDefault(x => x.SubjectName.Equals("OOD", StringComparison.OrdinalIgnoreCase));
            if (ood != null) return ood;

            string today = DateTime.Now.DayOfWeek.ToString();
            return _scheduleList.FirstOrDefault(x => x.DayOfWeek.Equals(today, StringComparison.OrdinalIgnoreCase))
                   ?? _scheduleList.FirstOrDefault();
        }

        private void UpdateCurrentClassBanner()
        {
            var match = GetCurrentOrFeaturedClass();
            TxtCurrentClassBanner.Text = match != null
                ? $"Current Class: {match.SubjectName} in {match.RoomNumber} (Ends at {match.EndTime})"
                : "Current Class: No classes scheduled yet";
        }

        // ---------------- DATABASE SAVE / LOAD ----------------
        private async void BtnSaveToDb_Click(object? sender, RoutedEventArgs e)
        {
            try
            {
                switch (_activeFeature)
                {
                    case "Budget":
                        _repo.SaveBudgetEntries(_student.StudentID, _budgetList);
                        GridBudget.ItemsSource = null;
                        GridBudget.ItemsSource = _budgetList;
                        break;
                    case "Todo":
                        _repo.SaveTodoItems(_student.StudentID, _todoList);
                        GridTodo.ItemsSource = null;
                        GridTodo.ItemsSource = _todoList;
                        break;
                    case "Schedule":
                        _repo.SaveClassSchedules(_student.StudentID, _scheduleList);
                        RenderWeeklyTimetable();
                        break;
                }

                await DialogHelper.ShowMessage(this, "Saved", "All changes have been saved to StivityDB.");
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowMessage(this, "SQL Error", ex.Message);
            }
        }

        private async void BtnSavedHistory_Click(object? sender, RoutedEventArgs e)
        {
            LoadAllStudentData();
            await DialogHelper.ShowMessage(this, "Saved History", "Reloaded latest saved records from StivityDB.");
        }
    }
}
