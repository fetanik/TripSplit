using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TripSplit.Api.Models;

namespace TripSplit.Api.Data;

public class AppDbContext
    : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(
        DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Trip> Trips =>
        Set<Trip>();

    public DbSet<Participant> Participants =>
        Set<Participant>();

    public DbSet<Expense> Expenses =>
        Set<Expense>();

    public DbSet<ExpenseShare> ExpenseShares =>
        Set<ExpenseShare>();

    public DbSet<SettlementPayment> SettlementPayments =>
        Set<SettlementPayment>();

    public DbSet<TripActivity> TripActivities =>
        Set<TripActivity>();

    public DbSet<ChecklistItem> ChecklistItems =>
        Set<ChecklistItem>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Користувач -> Подорожі
        modelBuilder.Entity<Trip>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(
                trip => trip.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Trip -> Participants
        modelBuilder.Entity<Participant>()
            .HasOne<Trip>()
            .WithMany()
            .HasForeignKey(
                participant => participant.TripId)
            .OnDelete(DeleteBehavior.Cascade);

        // Trip -> Expenses
        modelBuilder.Entity<Expense>()
            .HasOne<Trip>()
            .WithMany()
            .HasForeignKey(
                expense => expense.TripId)
            .OnDelete(DeleteBehavior.Cascade);

        // Participant -> Expenses
        modelBuilder.Entity<Expense>()
            .HasOne<Participant>()
            .WithMany()
            .HasForeignKey(
                expense =>
                    expense.PaidByParticipantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Expense -> ExpenseShares
        modelBuilder.Entity<ExpenseShare>()
            .HasOne<Expense>()
            .WithMany()
            .HasForeignKey(
                share => share.ExpenseId)
            .OnDelete(DeleteBehavior.Cascade);

        // Participant -> ExpenseShares
        modelBuilder.Entity<ExpenseShare>()
            .HasOne<Participant>()
            .WithMany()
            .HasForeignKey(
                share => share.ParticipantId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ExpenseShare>()
            .HasIndex(
                share => new
                {
                    share.ExpenseId,
                    share.ParticipantId
                })
            .IsUnique();

        modelBuilder.Entity<Expense>()
            .Property(
                expense => expense.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ExpenseShare>()
            .Property(
                share => share.ShareAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Participant>()
            .Property(participant => participant.PaymentLink)
            .HasMaxLength(1000);

        modelBuilder.Entity<SettlementPayment>()
            .HasOne<Trip>()
            .WithMany()
            .HasForeignKey(payment => payment.TripId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SettlementPayment>()
            .HasOne<Participant>()
            .WithMany()
            .HasForeignKey(payment => payment.FromParticipantId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SettlementPayment>()
            .HasOne<Participant>()
            .WithMany()
            .HasForeignKey(payment => payment.ToParticipantId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SettlementPayment>()
            .Property(payment => payment.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SettlementPayment>()
            .Property(payment => payment.Note)
            .HasMaxLength(500);

        modelBuilder.Entity<Trip>()
            .Property(trip => trip.Budget)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Expense>()
            .Property(expense => expense.Category)
            .HasMaxLength(40);

        modelBuilder.Entity<Expense>()
            .Property(expense => expense.SplitMode)
            .HasMaxLength(16);

        modelBuilder.Entity<ExpenseShare>()
            .Property(share => share.SharePercent)
            .HasPrecision(5, 2);

        modelBuilder.Entity<TripActivity>()
            .HasOne<Trip>()
            .WithMany()
            .HasForeignKey(activity => activity.TripId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TripActivity>()
            .Property(activity => activity.Title)
            .HasMaxLength(200);

        modelBuilder.Entity<TripActivity>()
            .Property(activity => activity.Place)
            .HasMaxLength(200);

        modelBuilder.Entity<TripActivity>()
            .Property(activity => activity.Category)
            .HasMaxLength(40);

        modelBuilder.Entity<TripActivity>()
            .Property(activity => activity.Notes)
            .HasMaxLength(2000);

        modelBuilder.Entity<TripActivity>()
            .Property(activity => activity.EstimatedCost)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ChecklistItem>()
            .HasOne<Trip>()
            .WithMany()
            .HasForeignKey(item => item.TripId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ChecklistItem>()
            .Property(item => item.Title)
            .HasMaxLength(200);

        modelBuilder.Entity<ChecklistItem>()
            .Property(item => item.Category)
            .HasMaxLength(40);
    }
}