using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Microsoft.EntityFrameworkCore;
using SemesterProject.Data;
using SemesterProject.Models;

namespace SemesterProject.Views;

public sealed class CandidateRowViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Symbol { get; init; } = string.Empty;
    public int PositionId { get; init; }
    public string PositionTitle { get; init; } = string.Empty;
}

public partial class CandidatesView : UserControl
{
    private readonly ObservableCollection<Position> _positions = new();
    private readonly ObservableCollection<CandidateRowViewModel> _candidates = new();
    private List<Position> _dropdownPositions = new();

    public CandidatesView()
    {
        InitializeComponent();
        PositionsListBox.ItemsSource = _positions;
        CandidatesListBox.ItemsSource = _candidates;

        LoadPositions();
        LoadCandidates();
    }

    private void LoadPositions()
    {
        using var db = new AppDbContext();
        _dropdownPositions = db.Positions.OrderBy(p => p.Id).ToList();

        _positions.Clear();
        foreach (Position pos in _dropdownPositions)
        {
            _positions.Add(pos);
        }

        string? previousFilter = PositionFilterCombo.SelectedItem?.ToString();

        PositionFilterCombo.Items.Clear();
        PositionFilterCombo.Items.Add("All Positions");
        CandidatePositionCombo.Items.Clear();

        foreach (Position pos in _dropdownPositions)
        {
            PositionFilterCombo.Items.Add(pos.Title);
            CandidatePositionCombo.Items.Add(pos.Title);
        }

        int filterIndex = 0;
        if (!string.IsNullOrEmpty(previousFilter))
        {
            for (int i = 0; i < PositionFilterCombo.Items.Count; i++)
            {
                if (PositionFilterCombo.Items[i]?.ToString() == previousFilter)
                {
                    filterIndex = i;
                    break;
                }
            }
        }
        PositionFilterCombo.SelectedIndex = filterIndex;

        if (CandidatePositionCombo.Items.Count > 0)
        {
            CandidatePositionCombo.SelectedIndex = 0;
        }
    }

    private void LoadCandidates()
    {
        if (_candidates is null || PositionFilterCombo is null)
        {
            return;
        }

        string? selectedFilter = PositionFilterCombo.SelectedItem?.ToString();
        bool showAll = string.IsNullOrEmpty(selectedFilter) || selectedFilter == "All Positions";

        using var db = new AppDbContext();
        var query = db.Candidates
            .Include(c => c.Position)
            .OrderBy(c => c.Id)
            .Select(c => new CandidateRowViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Symbol = c.Symbol,
                PositionId = c.PositionId,
                PositionTitle = c.Position != null ? c.Position.Title : string.Empty
            })
            .ToList();

        _candidates.Clear();
        foreach (CandidateRowViewModel row in query)
        {
            if (showAll || row.PositionTitle == selectedFilter)
            {
                _candidates.Add(row);
            }
        }
    }

    private void PositionFilterCombo_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        LoadCandidates();
    }

    private void PositionsListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (PositionsListBox.SelectedItem is Position pos)
        {
            PositionTitleBox.Text = pos.Title;
        }
    }

    private void CandidatesListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (CandidatesListBox.SelectedItem is not CandidateRowViewModel row)
        {
            return;
        }

        CandidateNameBox.Text = row.Name;
        CandidateSymbolBox.Text = row.Symbol;
        for (int i = 0; i < CandidatePositionCombo.Items.Count; i++)
        {
            if (CandidatePositionCombo.Items[i]?.ToString() == row.PositionTitle)
            {
                CandidatePositionCombo.SelectedIndex = i;
                break;
            }
        }
    }

    private void AddPosition_Click(object? sender, RoutedEventArgs e)
    {
        string title = PositionTitleBox.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title))
        {
            CandidateFeedbackText.Text = "Enter a position title.";
            return;
        }

        using var db = new AppDbContext();
        db.Positions.Add(new Position { Title = title });
        db.SaveChanges();

        PositionTitleBox.Text = string.Empty;
        LoadPositions();
        LoadCandidates();
        CandidateFeedbackText.Text = $"Added position '{title}'.";
    }

    private void UpdatePosition_Click(object? sender, RoutedEventArgs e)
    {
        if (PositionsListBox.SelectedItem is not Position selected)
        {
            CandidateFeedbackText.Text = "Select a position to update.";
            return;
        }

        string title = PositionTitleBox.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title))
        {
            CandidateFeedbackText.Text = "Position title cannot be empty.";
            return;
        }

        using var db = new AppDbContext();
        Position? entity = db.Positions.Find(selected.Id);
        if (entity is not null)
        {
            entity.Title = title;
            db.SaveChanges();
        }

        LoadPositions();
        LoadCandidates();
        CandidateFeedbackText.Text = $"Updated position to '{title}'.";
    }

    private void RemovePosition_Click(object? sender, RoutedEventArgs e)
    {
        if (PositionsListBox.SelectedItem is not Position selected)
        {
            CandidateFeedbackText.Text = "Select a position to remove.";
            return;
        }

        try
        {
            using var db = new AppDbContext();
            Position? entity = db.Positions.Find(selected.Id);
            if (entity is not null)
            {
                db.Positions.Remove(entity);
                db.SaveChanges();
            }

            PositionTitleBox.Text = string.Empty;
            LoadPositions();
            LoadCandidates();
            CandidateFeedbackText.Text = $"Removed position '{selected.Title}'.";
        }
        catch (DbUpdateException)
        {
            CandidateFeedbackText.Text = "Cannot remove position that already has votes.";
        }
    }

    private void AddCandidate_Click(object? sender, RoutedEventArgs e)
    {
        string name = CandidateNameBox.Text?.Trim() ?? string.Empty;
        string symbol = CandidateSymbolBox.Text?.Trim() ?? string.Empty;
        int posIdx = CandidatePositionCombo.SelectedIndex;

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(symbol) || posIdx < 0 || posIdx >= _dropdownPositions.Count)
        {
            CandidateFeedbackText.Text = "Enter Name, Symbol, and select a Position.";
            return;
        }

        Position pos = _dropdownPositions[posIdx];

        using var db = new AppDbContext();
        db.Candidates.Add(new Candidate
        {
            Name = name,
            Symbol = symbol,
            PositionId = pos.Id
        });
        db.SaveChanges();

        CandidateNameBox.Text = string.Empty;
        CandidateSymbolBox.Text = string.Empty;
        LoadCandidates();
        CandidateFeedbackText.Text = $"Registered candidate {name} ({symbol}) under {pos.Title}.";
    }

    private void UpdateCandidate_Click(object? sender, RoutedEventArgs e)
    {
        if (CandidatesListBox.SelectedItem is not CandidateRowViewModel selected)
        {
            CandidateFeedbackText.Text = "Select a candidate to update.";
            return;
        }

        string name = CandidateNameBox.Text?.Trim() ?? string.Empty;
        string symbol = CandidateSymbolBox.Text?.Trim() ?? string.Empty;
        int posIdx = CandidatePositionCombo.SelectedIndex;

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(symbol) || posIdx < 0 || posIdx >= _dropdownPositions.Count)
        {
            CandidateFeedbackText.Text = "Enter Name, Symbol, and select a Position.";
            return;
        }

        using var db = new AppDbContext();
        Candidate? entity = db.Candidates.Find(selected.Id);
        if (entity is not null)
        {
            entity.Name = name;
            entity.Symbol = symbol;
            entity.PositionId = _dropdownPositions[posIdx].Id;
            db.SaveChanges();
        }

        LoadCandidates();
        CandidateFeedbackText.Text = $"Updated candidate {name}.";
    }

    private void RemoveCandidate_Click(object? sender, RoutedEventArgs e)
    {
        if (CandidatesListBox.SelectedItem is not CandidateRowViewModel selected)
        {
            CandidateFeedbackText.Text = "Select a candidate row to remove.";
            return;
        }

        using var db = new AppDbContext();
        Candidate? entity = db.Candidates.Find(selected.Id);
        if (entity is not null)
        {
            db.Candidates.Remove(entity);
            db.SaveChanges();
        }

        CandidateNameBox.Text = string.Empty;
        CandidateSymbolBox.Text = string.Empty;
        LoadCandidates();
        CandidateFeedbackText.Text = $"Removed candidate {selected.Name}.";
    }
}
