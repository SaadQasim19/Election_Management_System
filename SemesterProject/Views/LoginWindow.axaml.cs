using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SemesterProject.Data;
using SemesterProject.Models;

namespace SemesterProject.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        ApplyDemoCredentials();
    }

    private void RoleComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (UsernameTextBox is null || PasswordTextBox is null)
        {
            return;
        }

        ApplyDemoCredentials();
    }

    private void DemoFillButton_Click(object? sender, RoutedEventArgs e)
    {
        ApplyDemoCredentials();
    }

    private void ApplyDemoCredentials()
    {
        bool isAdmin = RoleComboBox.SelectedIndex == 0;
        UsernameTextBox.Text = isAdmin ? "admin" : "officer";
        PasswordTextBox.Text = "123";
        if (ErrorTextBlock is not null)
        {
            ErrorTextBlock.IsVisible = false;
        }
    }

    private void LoginButton_Click(object? sender, RoutedEventArgs e)
    {
        string username = UsernameTextBox.Text?.Trim() ?? string.Empty;
        string password = PasswordTextBox.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            ErrorTextBlock.Text = "Please enter both username and password.";
            ErrorTextBlock.IsVisible = true;
            return;
        }

        UserRole selectedRole = RoleComboBox.SelectedIndex == 0
            ? UserRole.Admin
            : UserRole.PollingOfficer;

        using var db = new AppDbContext();
        User? user = db.Users.FirstOrDefault(u =>
            u.Username == username &&
            u.Password == password &&
            u.Role == selectedRole);

        if (user is null)
        {
            ErrorTextBlock.Text = "Invalid username, password, or role.";
            ErrorTextBlock.IsVisible = true;
            return;
        }

        var shell = new ShellWindow(user.Username, user.Role);
        shell.Show();
        Close();
    }
}
