using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SemesterProject.Data;
using SemesterProject.Models;

namespace SemesterProject.Views;

public partial class DashboardView : UserControl
{
    private readonly Action _onElectionStatusChanged;
    private readonly Action<string> _navigate;

    public DashboardView() : this(UserRole.Admin, () => { }, _ => { })
    {
    }

    public DashboardView(
        UserRole role,
        Action onElectionStatusChanged,
        Action<string> navigate)
    {
        InitializeComponent();
        _onElectionStatusChanged = onElectionStatusChanged;
        _navigate = navigate;

        bool isAdmin = role == UserRole.Admin;
        AdminControlPanel.IsVisible = isAdmin;
        OfficerNoteText.IsVisible = !isAdmin;
        QuickVotersBtn.IsVisible = isAdmin;
        QuickCandidatesBtn.IsVisible = isAdmin;

        RefreshMetrics();
        RefreshElectionControlUi();
    }

    private void RefreshMetrics()
    {
        using var db = new AppDbContext();
        int totalVoters = db.Voters.Count();
        int distinctVotersCast = db.Votes.Select(v => v.VoterId).Distinct().Count();
        int turnout = totalVoters == 0 ? 0 : (int)Math.Round(distinctVotersCast * 100.0 / totalVoters);

        TotalVotersText.Text = totalVoters.ToString();
        VotesCastText.Text = db.Votes.Count().ToString();
        TurnoutText.Text = $"{distinctVotersCast}/{totalVoters} voters ({turnout}%)";
        PositionsCountText.Text = db.Positions.Count().ToString();
        CandidatesCountText.Text = db.Candidates.Count().ToString();
    }

    private void RefreshElectionControlUi()
    {
        using var db = new AppDbContext();
        bool isOpen = db.Settings.FirstOrDefault(s => s.Id == 1)?.IsElectionOpen ?? false;

        if (isOpen)
        {
            ElectionStateDescription.Text = "Election Status: OPEN (Voting enabled).";
            ToggleElectionButton.Content = "Close Election";
        }
        else
        {
            ElectionStateDescription.Text = "Election Status: CLOSED (Voting locked, winners declared).";
            ToggleElectionButton.Content = "Open Election";
        }
    }

    private void ToggleElectionButton_Click(object? sender, RoutedEventArgs e)
    {
        using var db = new AppDbContext();
        Setting? setting = db.Settings.FirstOrDefault(s => s.Id == 1);
        if (setting is null)
        {
            setting = new Setting { Id = 1, IsElectionOpen = true };
            db.Settings.Add(setting);
        }
        else
        {
            setting.IsElectionOpen = !setting.IsElectionOpen;
        }

        db.SaveChanges();
        RefreshElectionControlUi();
        _onElectionStatusChanged();
    }

    private void QuickVoters_Click(object? sender, RoutedEventArgs e) => _navigate("Voters");
    private void QuickCandidates_Click(object? sender, RoutedEventArgs e) => _navigate("Candidates");
    private void QuickVoting_Click(object? sender, RoutedEventArgs e) => _navigate("Voting");
    private void QuickResults_Click(object? sender, RoutedEventArgs e) => _navigate("Results");
}
