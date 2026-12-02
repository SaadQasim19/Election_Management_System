using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Microsoft.EntityFrameworkCore;
using SemesterProject.Data;
using SemesterProject.Models;

namespace SemesterProject.Views;

public partial class VotingView : UserControl
{
    private readonly Dictionary<string, RadioButton[]> _positionRadios = new();
    private Voter? _verifiedVoter;

    public VotingView()
    {
        InitializeComponent();
        BuildBallotSections();
        CheckElectionClosedBanner();
    }

    private static bool IsElectionCurrentlyOpen()
    {
        using var db = new AppDbContext();
        return db.Settings.FirstOrDefault(s => s.Id == 1)?.IsElectionOpen ?? false;
    }

    private void CheckElectionClosedBanner()
    {
        if (!IsElectionCurrentlyOpen())
        {
            ShowVerificationBanner(
                "ELECTION CLOSED",
                "The Admin has not opened the election yet. Voting is disabled.");
            BallotCard.IsEnabled = false;
        }
    }

    private void BuildBallotSections()
    {
        BallotPositionsHost.Children.Clear();
        _positionRadios.Clear();

        using var db = new AppDbContext();
        List<Position> positions = db.Positions
            .Include(p => p.Candidates)
            .OrderBy(p => p.Id)
            .ToList();

        if (positions.Count == 0)
        {
            BallotPositionsHost.Children.Add(new TextBlock
            {
                Text = "No positions or candidates registered yet. Ask Admin to add positions and candidates.",
                Foreground = Brushes.Black
            });
            return;
        }

        foreach (Position position in positions)
        {
            var optionsPanel = new StackPanel { Spacing = 6 };
            var radios = new List<RadioButton>();

            foreach (Candidate candidate in position.Candidates.OrderBy(c => c.Id))
            {
                var radio = new RadioButton
                {
                    GroupName = $"pos_{position.Id}",
                    Tag = candidate,
                    Content = $"{candidate.Name} (Symbol: {candidate.Symbol})"
                };
                radios.Add(radio);
                optionsPanel.Children.Add(radio);
            }

            if (radios.Count == 0)
            {
                optionsPanel.Children.Add(new TextBlock
                {
                    Text = "No candidates registered for this position.",
                    FontSize = 12,
                    Foreground = Brushes.Black
                });
            }

            _positionRadios[position.Title] = radios.ToArray();

            var sectionCard = new Border
            {
                Background = Brushes.White,
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10),
                Child = new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = position.Title,
                            FontSize = 14,
                            FontWeight = FontWeight.Bold,
                            Foreground = Brushes.Black
                        },
                        optionsPanel
                    }
                }
            };

            BallotPositionsHost.Children.Add(sectionCard);
        }
    }

    private void VerifyVoter_Click(object? sender, RoutedEventArgs e)
    {
        ReceiptBanner.IsVisible = false;

        if (!IsElectionCurrentlyOpen())
        {
            _verifiedVoter = null;
            CheckElectionClosedBanner();
            return;
        }

        string cnicOrReg = LookupVoterIdBox.Text?.Trim().ToUpperInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(cnicOrReg))
        {
            _verifiedVoter = null;
            BallotCard.IsEnabled = false;
            ShowVerificationBanner("MISSING ID", "Enter a Voter CNIC or Reg No to verify eligibility.");
            return;
        }

        using var db = new AppDbContext();
        Voter? voter = db.Voters
            .Include(v => v.Votes)
            .ThenInclude(vt => vt.Position)
            .FirstOrDefault(v => v.CnicOrRegNo.ToUpper() == cnicOrReg);

        if (voter is null)
        {
            _verifiedVoter = null;
            BallotCard.IsEnabled = false;
            ShowVerificationBanner("NOT FOUND", $"No registered voter matches '{cnicOrReg}'.");
            return;
        }

        if (!voter.IsEligible)
        {
            _verifiedVoter = null;
            BallotCard.IsEnabled = false;
            ShowVerificationBanner("INELIGIBLE", $"{voter.FullName} ({voter.CnicOrRegNo}) is marked as NOT eligible to vote.");
            return;
        }

        _verifiedVoter = voter;
        BallotCard.IsEnabled = true;

        int totalPositions = db.Positions.Count();
        if (voter.Votes.Count > 0)
        {
            string votedTitles = string.Join(", ", voter.Votes.Select(v => v.Position?.Title ?? $"Position#{v.PositionId}"));
            ShowVerificationBanner(
                "ELIGIBLE (PARTIAL / REPEAT GUARD ACTIVE)",
                $"Voter: {voter.FullName} ({voter.CnicOrRegNo}). Already voted in {voter.Votes.Count}/{totalPositions} position(s): {votedTitles}. Re-voting those positions is blocked by DB UNIQUE constraint.");
        }
        else
        {
            ShowVerificationBanner(
                "ELIGIBLE: BALLOT UNLOCKED",
                $"Voter: {voter.FullName} | CNIC/Reg No: {voter.CnicOrRegNo} | 0/{totalPositions} positions voted.");
        }
    }

    private void CastVote_Click(object? sender, RoutedEventArgs e)
    {
        if (_verifiedVoter is null)
        {
            return;
        }

        if (!IsElectionCurrentlyOpen())
        {
            _verifiedVoter = null;
            CheckElectionClosedBanner();
            return;
        }

        var chosen = new List<Candidate>();
        foreach (var pair in _positionRadios)
        {
            RadioButton? selected = pair.Value.FirstOrDefault(r => r.IsChecked == true);
            if (selected?.Tag is Candidate candidate)
            {
                chosen.Add(candidate);
            }
        }

        if (chosen.Count == 0)
        {
            ShowVerificationBanner("NO SELECTION", "Select at least one candidate to cast a vote.");
            return;
        }

        using var db = new AppDbContext();
        using var transaction = db.Database.BeginTransaction();

        try
        {
            DateTime now = DateTime.UtcNow;
            foreach (Candidate candidate in chosen)
            {
                db.Votes.Add(new Vote
                {
                    VoterId = _verifiedVoter.Id,
                    CandidateId = candidate.Id,
                    PositionId = candidate.PositionId,
                    CastAt = now
                });
            }

            db.SaveChanges();
            transaction.Commit();

            string summary = string.Join(", ", chosen.Select(c => $"{c.Name} ({c.Symbol})"));
            ReceiptText.Text = $"Transaction committed for {_verifiedVoter.FullName} ({_verifiedVoter.CnicOrRegNo}). Recorded {chosen.Count} vote(s): {summary}";
            ReceiptBanner.IsVisible = true;

            ShowVerificationBanner(
                "VOTE SUBMITTED",
                $"Saved {chosen.Count} vote(s) in SQLite transaction for {_verifiedVoter.CnicOrRegNo}.");

            _verifiedVoter = null;
            BallotCard.IsEnabled = false;
            ClearSelections();
        }
        catch (DbUpdateException)
        {
            transaction.Rollback();
            ReceiptBanner.IsVisible = false;
            ShowVerificationBanner(
                "BLOCKED: DOUBLE VOTING PREVENTED",
                $"Transaction rolled back: {_verifiedVoter.CnicOrRegNo} has already voted for one or more of the selected positions (UNIQUE VoterId + PositionId constraint).");
        }
    }

    private void ResetBooth_Click(object? sender, RoutedEventArgs e)
    {
        LookupVoterIdBox.Text = string.Empty;
        _verifiedVoter = null;
        BallotCard.IsEnabled = false;
        VerificationBanner.IsVisible = false;
        ReceiptBanner.IsVisible = false;
        ClearSelections();
        CheckElectionClosedBanner();
    }

    private void ClearSelections()
    {
        foreach (RadioButton[] group in _positionRadios.Values)
        {
            foreach (RadioButton radio in group)
            {
                radio.IsChecked = false;
            }
        }
    }

    private void ShowVerificationBanner(string title, string detail)
    {
        VerificationBanner.IsVisible = true;
        VerificationTitleText.Text = title;
        VerificationDetailText.Text = detail;
    }
}
