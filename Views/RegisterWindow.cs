using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Stivity.Data;

namespace Stivity.Views
{
    public class RegisterWindow : Window
    {
        private readonly StivityRepository _repo;
        private readonly TextBox _txtStudentNumber = new() { Watermark = "Student Number", Height = 36 };
        private readonly TextBox _txtFullName = new() { Watermark = "Full Name", Height = 36 };
        private readonly TextBox _txtPassword = new() { Watermark = "Password", PasswordChar = '•', Height = 36 };
        private readonly TextBox _txtConfirm = new() { Watermark = "Confirm Password", PasswordChar = '•', Height = 36 };

        public RegisterWindow(StivityRepository repo)
        {
            _repo = repo;
            Title = "Stivity - Register Student";
            Width = 420;
            Height = 420;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            CanResize = false;

            var btnRegister = new Button
            {
                Content = "Register Account",
                Background = Brushes.DarkRed,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Height = 38
            };
            btnRegister.Click += async (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(_txtStudentNumber.Text) ||
                    string.IsNullOrWhiteSpace(_txtFullName.Text) ||
                    string.IsNullOrWhiteSpace(_txtPassword.Text))
                {
                    await DialogHelper.ShowMessage(this, "Missing Input", "Please fill in all fields.");
                    return;
                }

                if (_txtPassword.Text != _txtConfirm.Text)
                {
                    await DialogHelper.ShowMessage(this, "Password Mismatch", "Passwords do not match.");
                    return;
                }

                try
                {
                    if (_repo.RegisterStudent(_txtStudentNumber.Text, _txtFullName.Text, _txtPassword.Text))
                    {
                        await DialogHelper.ShowMessage(this, "Registered", "Account created! You can now sign in.");
                        Close();
                    }
                    else
                    {
                        await DialogHelper.ShowMessage(this, "Duplicate", "That student number is already registered.");
                    }
                }
                catch (Exception ex)
                {
                    await DialogHelper.ShowMessage(this, "SQL Error", ex.Message);
                }
            };

            Content = new Border
            {
                Padding = new Avalonia.Thickness(28),
                Background = Brushes.White,
                Child = new StackPanel
                {
                    Spacing = 10,
                    Children =
                    {
                        new TextBlock { Text = "Create Student Account", FontSize = 22, FontWeight = FontWeight.Bold, Foreground = Brushes.DarkRed },
                        _txtStudentNumber,
                        _txtFullName,
                        _txtPassword,
                        _txtConfirm,
                        btnRegister
                    }
                }
            };
        }
    }

    public static class DialogHelper
    {
        public static async Task ShowMessage(Window owner, string title, string message)
        {
            var okBtn = new Button
            {
                Content = "OK",
                Background = Brushes.DarkRed,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Right,
                Padding = new Avalonia.Thickness(18, 6)
            };

            var dialog = new Window
            {
                Title = title,
                Width = 380,
                Height = 180,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                CanResize = false
            };

            okBtn.Click += (_, _) => dialog.Close();

            var bottomPanel = new StackPanel
            {
                Children = { okBtn }
            };
            DockPanel.SetDock(bottomPanel, Dock.Bottom);

            dialog.Content = new Border
            {
                Padding = new Avalonia.Thickness(20),
                Background = Brushes.White,
                Child = new DockPanel
                {
                    Children =
                    {
                        bottomPanel,
                        new TextBlock
                        {
                            Text = message,
                            TextWrapping = TextWrapping.Wrap,
                            VerticalAlignment = VerticalAlignment.Center
                        }
                    }
                }
            };

            await dialog.ShowDialog(owner);
        }
    }
}
