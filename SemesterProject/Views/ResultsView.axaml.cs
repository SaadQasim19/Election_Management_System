using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Microsoft.EntityFrameworkCore;
using SemesterProject.Data;
using SemesterProject.Models;

namespace SemesterProject.Views;

public partial class ResultsView : UserControl
{
    private readonly Action _onElectionStatusChanged;

    public ResultsView() : this(UserRole.Admin, () => { })
    {
    }

    public ResultsView(UserRole role, Action onElectionStatusChanged)
    {
        InitializeComponent();
        _onElectionStatusChanged = onElectionStatusChanged;

        ToggleElectionStatusBtn.IsVisible = role == UserRole.Admin;
        RenderResults();
    }

    private void RenderResults()
    {
        using var db = new AppDbContext();
        bool isElectionOpen = db.Settings.FirstOrDefault(s => s.Id == 1)?.IsElectionOpen ?? false;

        if (isElectionOpen)
        {
            ResultsHeadlineText.Text = "Live Election Results (OPEN)";
            ResultsSubheadText.Text = "Current vote counts calculated from SQLite Votes table.";
            ToggleElectionStatusBtn.Content = "Close Election & Declare Winners";
        }
        else
        {
            ResultsHeadlineText.Text = "Final Election Results (CLOSED)";
            ResultsSubheadText.Text = "Election closed. Winners declared per position.";
            ToggleElectionStatusBtn.Content = "Open Election";
        }

        PositionResultsHost.Children.Clear();

        var voteCountsByCandidate = db.Votes
            .GroupBy(v => v.CandidateId)
            .Select(g => new { CandidateId = g.Key, VoteCount = g.Count() })
            .ToDictionary(x => x.CandidateId, x => x.VoteCount);

        List<Position> positions = db.Positions
            .Include(p => p.Candidates)
            .OrderBy(p => p.Id)
            .ToList();

        if (positions.Count == 0)
        {
            PositionResultsHost.Children.Add(new Border
            {
                Background = Brushes.White,
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12),
                Child = new TextBlock { Text = "No positions registered yet.", Foreground = Brushes.Black }
            });
            return;
        }

        foreach (Position position in positions)
        {
            var rankedCandidates = position.Candidates
                .Select(c => new
                {
                    Candidate = c,
                    Votes = voteCountsByCandidate.GetValueOrDefault(c.Id, 0)
                })
                .OrderByDescending(x => x.Votes)
                .ThenBy(x => x.Candidate.Id)
                .ToList();

            int totalVotes = rankedCandidates.Sum(x => x.Votes);
            int maxVotes = rankedCandidates.Count > 0 ? rankedCandidates[0].Votes : 0;

            var rowsPanel = new StackPanel { Spacing = 8 };

            if (rankedCandidates.Count == 0)
            {
                rowsPanel.Children.Add(new TextBlock
                {
                    Text = "No candidates registered for this position.",
                    Foreground = Brushes.Black
                });
            }

            foreach (var entry in rankedCandidates)
            {
                double pct = totalVotes == 0 ? 0 : entry.Votes * 100.0 / totalVotes;
                bool isTop = entry.Votes == maxVotes && maxVotes > 0;

                var headerRow = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"),
                    ColumnSpacing = 8
                };

                headerRow.Children.Add(new TextBlock
                {
                    Text = $"{entry.Candidate.Name} (Symbol: {entry.Candidate.Symbol})",
                    FontWeight = isTop ? FontWeight.Bold : FontWeight.Normal,
                    Foreground = Brushes.Black
                });

                if (isTop)
                {
                    var badge = new TextBlock
                    {
                        Text = isElectionOpen ? "[LEADING]" : "[WINNER]",
                        FontSize = 12,
                        FontWeight = FontWeight.Bold,
                        Foreground = Brushes.Black
                    };
                    Grid.SetColumn(badge, 1);
                    headerRow.Children.Add(badge);
                }

                var countText = new TextBlock
                {
                    Text = $"{entry.Votes} votes ({pct:0.0}%)",
                    Foreground = Brushes.Black
                };
                Grid.SetColumn(countText, 2);
                headerRow.Children.Add(countText);

                var progress = new ProgressBar
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = pct,
                    Height = 8,
                    Foreground = Brushes.Black,
                    Background = SolidColorBrush.Parse("#E5E5E5")
                };

                rowsPanel.Children.Add(new StackPanel
                {
                    Spacing = 3,
                    Children = { headerRow, progress }
                });
            }

            var card = new Border
            {
                Background = Brushes.White,
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12),
                Child = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = $"{position.Title} (Total Votes: {totalVotes})",
                            FontSize = 14,
                            FontWeight = FontWeight.Bold,
                            Foreground = Brushes.Black
                        },
                        rowsPanel
                    }
                }
            };

            PositionResultsHost.Children.Add(card);
        }
    }

    private void ToggleElection_Click(object? sender, RoutedEventArgs e)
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
        _onElectionStatusChanged();
        RenderResults();
    }

    private async void ReportPreview_Click(object? sender, RoutedEventArgs e)
    {
        using var db = new AppDbContext();
        bool isElectionOpen = db.Settings.FirstOrDefault(s => s.Id == 1)?.IsElectionOpen ?? false;

        var voteCountsByCandidate = db.Votes
            .GroupBy(v => v.CandidateId)
            .Select(g => new { CandidateId = g.Key, VoteCount = g.Count() })
            .ToDictionary(x => x.CandidateId, x => x.VoteCount);

        var sb = new StringBuilder();
        sb.AppendLine("Election Management System - Summary Report");
        sb.AppendLine($"Status: {(isElectionOpen ? "OPEN" : "CLOSED")}");
        sb.AppendLine($"Registered Voters: {db.Voters.Count()} | Total Cast Votes: {db.Votes.Count()}");
        sb.AppendLine(new string('-', 44));

        foreach (Position pos in db.Positions.Include(p => p.Candidates).OrderBy(p => p.Id))
        {
            var top = pos.Candidates
                .Select(c => new { c.Name, Votes = voteCountsByCandidate.GetValueOrDefault(c.Id, 0) })
                .OrderByDescending(x => x.Votes)
                .FirstOrDefault();

            string topLabel = top is not null ? $"{top.Name} ({top.Votes} votes)" : "No candidates";
            sb.AppendLine($"{pos.Title}: {topLabel}");
        }

        if (VisualRoot is not Window owner)
        {
            return;
        }

        var previewDialog = new Window
        {
            Title = "Election Summary Report",
            Width = 440,
            Height = 300,
            CanResize = false,
            Background = Brushes.White,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        var closeBtn = new Button
        {
            Content = "Close",
            Width = 90,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        closeBtn.Click += (_, _) => previewDialog.Close();

        previewDialog.Content = new StackPanel
        {
            Margin = new Thickness(16),
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = "Election Summary Report", FontSize = 15, FontWeight = FontWeight.Bold },
                new Border
                {
                    Background = Brushes.White,
                    BorderBrush = Brushes.Black,
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(10),
                    Child = new TextBlock { Text = sb.ToString(), TextWrapping = TextWrapping.Wrap, FontSize = 12.5 }
                },
                closeBtn
            }
        };

        await previewDialog.ShowDialog(owner);
    }
}
