using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SemesterProject.Models;

public enum UserRole
{
    Admin,
    PollingOfficer
}

[Index(nameof(Username), IsUnique = true)]
public sealed class User
{
    public int Id { get; set; }

    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public UserRole Role { get; set; }
}

[Index(nameof(CnicOrRegNo), IsUnique = true)]
public sealed class Voter
{
    public int Id { get; set; }

    [Required]
    public string CnicOrRegNo { get; set; } = string.Empty;

    [Required]
    public string FullName { get; set; } = string.Empty;

    public bool IsEligible { get; set; } = true;

    public ICollection<Vote> Votes { get; set; } = new List<Vote>();
}

public sealed class Position
{
    public int Id { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty;

    public ICollection<Candidate> Candidates { get; set; } = new List<Candidate>();
    public ICollection<Vote> Votes { get; set; } = new List<Vote>();
}

public sealed class Candidate
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Symbol { get; set; } = string.Empty;

    public int PositionId { get; set; }
    public Position? Position { get; set; }

    public ICollection<Vote> Votes { get; set; } = new List<Vote>();
}

[Index(nameof(VoterId), nameof(PositionId), IsUnique = true)]
public sealed class Vote
{
    public int Id { get; set; }

    public int VoterId { get; set; }
    public Voter? Voter { get; set; }

    public int CandidateId { get; set; }
    public Candidate? Candidate { get; set; }

    public int PositionId { get; set; }
    public Position? Position { get; set; }

    public DateTime CastAt { get; set; }
}

public sealed class Setting
{
    public int Id { get; set; }
    public bool IsElectionOpen { get; set; }
}
