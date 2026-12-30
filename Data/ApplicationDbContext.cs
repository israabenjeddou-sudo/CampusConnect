using CampusConnect.Models;
using CampusConnect.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<User>(options)
{
    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
    public DbSet<MemberSubscription> MemberSubscriptions => Set<MemberSubscription>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<SportsSession> SportsSessions => Set<SportsSession>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<MembershipPlan>().Property(plan => plan.MonthlyPrice).HasPrecision(10, 2);
        builder.Entity<Payment>().Property(payment => payment.Amount).HasPrecision(10, 2);
        builder.Entity<MemberSubscription>()
            .HasOne(subscription => subscription.Member)
            .WithMany(user => user.Subscriptions)
            .HasForeignKey(subscription => subscription.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Payment>()
            .HasOne(payment => payment.Member)
            .WithMany(user => user.Payments)
            .HasForeignKey(payment => payment.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SportsSession>()
            .HasOne(session => session.Coach)
            .WithMany(user => user.CoachedSessions)
            .HasForeignKey(session => session.CoachId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Reservation>()
            .HasOne(reservation => reservation.Member)
            .WithMany(user => user.Reservations)
            .HasForeignKey(reservation => reservation.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<UserNotification>()
            .HasOne(notification => notification.User)
            .WithMany(user => user.Notifications)
            .HasForeignKey(notification => notification.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Reservation>()
            .HasIndex(reservation => new { reservation.SessionId, reservation.MemberId })
            .IsUnique();
        builder.Entity<Payment>()
            .HasOne(payment => payment.RecordedBy)
            .WithMany()
            .HasForeignKey(payment => payment.RecordedById)
            .OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Reservation>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(reservation => reservation.AttendanceMarkedById)
            .OnDelete(DeleteBehavior.SetNull);
        builder.Entity<AuditLog>()
            .HasIndex(log => log.OccurredAtUtc);
        builder.Entity<AuditLog>()
            .HasIndex(log => new { log.EntityType, log.EntityId });
    }
}
