using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SemesterProject.Data;
using SemesterProject.Models;

namespace SemesterProject.Views;

public partial class ShellWindow : Window
{
    private readonly UserRole _role;

    public ShellWindow() : this("admin", UserRole.Admin)
    {
    }

    public ShellWindow(string username, UserRole role)
    {
        InitializeComponent();
        _role = role;

        string roleLabel = role == UserRole.Admin ? "Admin" : "Polling Officer";
        UserInfoText.Text = $"User: {username} ({roleLabel})";
        ElectionNameText.Text = "Election Management System - SQLite Edition";

        bool isAdmin = role == UserRole.Admin;
        NavVotersButton.IsVisible = isAdmin;
        NavCandidatesButton.IsVisible = isAdmin;

        RefreshElectionStatusBadge();
        NavigateTo("Dashboard", NavDashboardButton, new DashboardView(_role, RefreshElectionStatusBadge, NavigateByKey));
    }

    public void RefreshElectionStatusBadge()
    {
        using var db = new AppDbContext();
        bool isOpen = db.Settings.FirstOrDefault(s => s.Id == 1)?.IsElectionOpen ?? false;
        ElectionStatusText.Text = isOpen ? "STATUS: OPEN" : "STATUS: CLOSED";
    }

    private void NavigateByKey(string key)
    {
        switch (key)
        {
            case "Voters" when _role == UserRole.Admin:
                NavigateTo("Voter Registration", NavVotersButton, new VotersView());
                break;
            case "Candidates" when _role == UserRole.Admin:
                NavigateTo("Positions & Candidates", NavCandidatesButton, new CandidatesView());
                break;
            case "Voting":
                NavigateTo("Voting Booth", NavVotingButton, new VotingView());
                break;
            case "Results":
                NavigateTo("Results & Reports", NavResultsButton, new ResultsView(_role, RefreshElectionStatusBadge));
                break;
            default:
                NavigateTo("Dashboard", NavDashboardButton, new DashboardView(_role, RefreshElectionStatusBadge, NavigateByKey));
                break;
        }
    }

    private void NavigateTo(string title, Button activeButton, UserControl view)
    {
        PageTitleText.Text = $"Current Screen: {title}";
        ModuleHost.Content = view;

        Button[] navButtons =
        {
            NavDashboardButton,
            NavVotersButton,
            NavCandidatesButton,
            NavVotingButton,
            NavResultsButton
        };

        foreach (Button btn in navButtons)
        {
            btn.Classes.Remove("navActive");
            btn.Classes.Remove("nav");
            btn.Classes.Add(btn == activeButton ? "navActive" : "nav");
        }
    }

    private void NavDashboard_Click(object? sender, RoutedEventArgs e) => NavigateByKey("Dashboard");
    private void NavVoters_Click(object? sender, RoutedEventArgs e) => NavigateByKey("Voters");
    private void NavCandidates_Click(object? sender, RoutedEventArgs e) => NavigateByKey("Candidates");
    private void NavVoting_Click(object? sender, RoutedEventArgs e) => NavigateByKey("Voting");
    private void NavResults_Click(object? sender, RoutedEventArgs e) => NavigateByKey("Results");

    private void LogoutButton_Click(object? sender, RoutedEventArgs e)
    {
        new LoginWindow().Show();
        Close();
    }
}
