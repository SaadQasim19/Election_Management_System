using System;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Microsoft.EntityFrameworkCore;
using SemesterProject.Data;
using SemesterProject.Models;

namespace SemesterProject.Views;

public sealed class VoterRowViewModel
{
    public int Id { get; init; }
    public string CnicOrRegNo { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public bool IsEligible { get; init; }
    public int VotesCount { get; init; }

    public string EligibleText => IsEligible ? "Yes" : "No";
    public string VoteStatusText => VotesCount > 0 ? $"Voted ({VotesCount})" : "Not Voted";
}

public partial class VotersView : UserControl
{
    private readonly ObservableCollection<VoterRowViewModel> _voters = new();

    public VotersView()
    {
        InitializeComponent();
        VotersListBox.ItemsSource = _voters;
        LoadVoters();
    }

    private void LoadVoters()
    {
        if (_voters is null || SearchBox is null || FilterComboBox is null)
        {
            return;
        }

        string query = SearchBox.Text?.Trim() ?? string.Empty;
        int filterIndex = FilterComboBox.SelectedIndex;

        using var db = new AppDbContext();
        var rows = db.Voters
            .Include(v => v.Votes)
            .OrderBy(v => v.Id)
            .Select(v => new VoterRowViewModel
            {
                Id = v.Id,
                CnicOrRegNo = v.CnicOrRegNo,
                FullName = v.FullName,
                IsEligible = v.IsEligible,
                VotesCount = v.Votes.Count
            })
            .ToList();

        _voters.Clear();
        foreach (VoterRowViewModel row in rows)
        {
            bool matchesFilter = filterIndex switch
            {
                1 => row.IsEligible,
                2 => !row.IsEligible,
                3 => row.VotesCount > 0,
                _ => true
            };

            bool matchesQuery = string.IsNullOrEmpty(query) ||
                row.CnicOrRegNo.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                row.FullName.Contains(query, StringComparison.OrdinalIgnoreCase);

            if (matchesFilter && matchesQuery)
            {
                _voters.Add(row);
            }
        }
    }

    private void SearchBox_TextChanged(object? sender, TextChangedEventArgs e) => LoadVoters();
    private void FilterComboBox_SelectionChanged(object? sender, SelectionChangedEventArgs e) => LoadVoters();

    private void VotersListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (VotersListBox.SelectedItem is not VoterRowViewModel row)
        {
            return;
        }

        VoterIdBox.Text = row.CnicOrRegNo;
        FullNameBox.Text = row.FullName;
        IsEligibleCheckBox.IsChecked = row.IsEligible;
    }

    private void AddVoter_Click(object? sender, RoutedEventArgs e)
    {
        string cnicOrReg = VoterIdBox.Text?.Trim().ToUpperInvariant() ?? string.Empty;
        string name = FullNameBox.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(cnicOrReg) || string.IsNullOrWhiteSpace(name))
        {
            ShowFeedback("Enter both CNIC/Reg No and Full Name.");
            return;
        }

        try
        {
            using var db = new AppDbContext();
            db.Voters.Add(new Voter
            {
                CnicOrRegNo = cnicOrReg,
                FullName = name,
                IsEligible = IsEligibleCheckBox.IsChecked == true
            });
            db.SaveChanges();

            ClearFields();
            LoadVoters();
            ShowFeedback($"Added voter {cnicOrReg} ({name}).");
        }
        catch (DbUpdateException)
        {
            ShowFeedback($"CNIC / Reg No '{cnicOrReg}' already exists (UNIQUE constraint).");
        }
    }

    private void UpdateVoter_Click(object? sender, RoutedEventArgs e)
    {
        if (VotersListBox.SelectedItem is not VoterRowViewModel selected)
        {
            ShowFeedback("Select a voter row first to update.");
            return;
        }

        string cnicOrReg = VoterIdBox.Text?.Trim().ToUpperInvariant() ?? string.Empty;
        string name = FullNameBox.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(cnicOrReg) || string.IsNullOrWhiteSpace(name))
        {
            ShowFeedback("CNIC/Reg No and Full Name cannot be empty.");
            return;
        }

        try
        {
            using var db = new AppDbContext();
            Voter? entity = db.Voters.Find(selected.Id);
            if (entity is null)
            {
                ShowFeedback("Selected voter no longer exists.");
                LoadVoters();
                return;
            }

            entity.CnicOrRegNo = cnicOrReg;
            entity.FullName = name;
            entity.IsEligible = IsEligibleCheckBox.IsChecked == true;
            db.SaveChanges();

            LoadVoters();
            ShowFeedback($"Updated voter {cnicOrReg}.");
        }
        catch (DbUpdateException)
        {
            ShowFeedback($"CNIC / Reg No '{cnicOrReg}' is already used by another voter.");
        }
    }

    private void DeleteVoter_Click(object? sender, RoutedEventArgs e)
    {
        if (VotersListBox.SelectedItem is not VoterRowViewModel selected)
        {
            ShowFeedback("Select a voter row first to delete.");
            return;
        }

        using var db = new AppDbContext();
        Voter? entity = db.Voters.Find(selected.Id);
        if (entity is not null)
        {
            db.Voters.Remove(entity);
            db.SaveChanges();
        }

        ClearFields();
        LoadVoters();
        ShowFeedback($"Deleted voter {selected.CnicOrRegNo}.");
    }

    private void ClearForm_Click(object? sender, RoutedEventArgs e)
    {
        ClearFields();
        VoterFeedbackBorder.IsVisible = false;
    }

    private void ClearFields()
    {
        VotersListBox.SelectedIndex = -1;
        VoterIdBox.Text = string.Empty;
        FullNameBox.Text = string.Empty;
        IsEligibleCheckBox.IsChecked = true;
    }

    private void ShowFeedback(string message)
    {
        VoterFeedbackText.Text = message;
        VoterFeedbackBorder.IsVisible = true;
    }
}
