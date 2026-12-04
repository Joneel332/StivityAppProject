using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Stivity.Data;

namespace Stivity.Views
{
    public partial class LoginWindow : Window
    {
        private readonly StivityRepository _repo = new();

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void WindowDragArea_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                BeginMoveDrag(e);
            }
        }

        private void BtnMinimize_Click(object? sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnClose_Click(object? sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ChkShowPassword_Changed(object? sender, RoutedEventArgs e)
        {
            TxtPassword.PasswordChar = ChkShowPassword.IsChecked == true ? '\0' : '•';
        }

        private async void BtnSignIn_Click(object? sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtStudentId.Text) || string.IsNullOrWhiteSpace(TxtPassword.Text))
            {
                await DialogHelper.ShowMessage(this, "Missing Input", "Please enter both your Student ID and Password.");
                return;
            }

            try
            {
                var student = _repo.Login(TxtStudentId.Text, TxtPassword.Text);
                if (student == null)
                {
                    await DialogHelper.ShowMessage(this, "Login Failed", "Invalid Student ID or Password.");
                    return;
                }

                var mainWindow = new MainHubWindow(student);
                mainWindow.Show();
                Close();
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowMessage(this, "Database Error", ex.Message);
            }
        }

        private async void BtnCreateAccount_Click(object? sender, RoutedEventArgs e)
        {
            var regWindow = new RegisterWindow(_repo);
            await regWindow.ShowDialog(this);
        }

        private async void BtnForgotPassword_Click(object? sender, RoutedEventArgs e)
        {
            await DialogHelper.ShowMessage(this, "Password Help",
                "Use sample account 543210 / stivity123 or register a new student account.");
        }
    }
}
