using Microsoft.EntityFrameworkCore;
using SemesterProject.Models;

namespace SemesterProject.Data;

public sealed class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Voter> Voters => Set<Voter>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<Vote> Votes => Set<Vote>();
    public DbSet<Setting> Settings => Set<Setting>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite("Data Source=election.db");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>().HasData(
            new User { Id = 1, Username = "admin", Password = "123", Role = UserRole.Admin },
            new User { Id = 2, Username = "officer", Password = "123", Role = UserRole.PollingOfficer }
        );

        modelBuilder.Entity<Setting>().HasData(
            new Setting { Id = 1, IsElectionOpen = false }
        );

        modelBuilder.Entity<Candidate>()
            .HasOne(c => c.Position)
            .WithMany(p => p.Candidates)
            .HasForeignKey(c => c.PositionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Vote>()
            .HasOne(v => v.Voter)
            .WithMany(vt => vt.Votes)
            .HasForeignKey(v => v.VoterId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Vote>()
            .HasOne(v => v.Candidate)
            .WithMany(c => c.Votes)
            .HasForeignKey(v => v.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Vote>()
            .HasOne(v => v.Position)
            .WithMany(p => p.Votes)
            .HasForeignKey(v => v.PositionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
