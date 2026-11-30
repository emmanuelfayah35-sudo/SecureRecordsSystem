using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SecureRecordsSystem.Models;

namespace SecureRecordsSystem.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Record> Records { get; set; }

    public DbSet<AuditLog> AuditLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Generate unique sequential record numbers.
builder.HasSequence<long>("RecordNumberSequence")
    .StartsAt(1)
    .IncrementsBy(1);

        // Prevent duplicate record reference numbers.
        builder.Entity<Record>()
            .HasIndex(r => r.RecordNumber)
            .IsUnique();

        // Link every record to the user who created it.
        builder.Entity<Record>()
            .HasOne(r => r.CreatedByUser)
            .WithMany()
            .HasForeignKey(r => r.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Improve audit history searches by user and date.
        builder.Entity<AuditLog>()
            .HasIndex(a => new { a.UserId, a.Timestamp });

        // Improve searches by affected record.
        builder.Entity<AuditLog>()
            .HasIndex(a => new { a.EntityType, a.EntityId });
    }
}