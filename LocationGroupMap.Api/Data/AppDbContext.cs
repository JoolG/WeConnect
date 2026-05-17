using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using LocationGroupMap.Shared;

namespace LocationGroupMap.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<MeetingPoint> MeetingPoints => Set<MeetingPoint>();
    public DbSet<LocationUpdate> LocationUpdates => Set<LocationUpdate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Group configuration
        modelBuilder.Entity<Group>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.JoinCode).IsRequired().HasMaxLength(10);
            entity.Property(e => e.OwnerId).IsRequired().HasMaxLength(128);
            entity.HasIndex(e => e.JoinCode).IsUnique();
        });

        // GroupMember configuration
        modelBuilder.Entity<GroupMember>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.DisplayName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Color).HasMaxLength(7).HasDefaultValue("#FF0000");
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(128);
            entity.HasOne<Group>().WithMany().HasForeignKey("GroupId");
            entity.HasIndex(e => new { e.GroupId, e.UserId }).IsUnique();
        });

        // MeetingPoint configuration
        modelBuilder.Entity<MeetingPoint>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.CreatedBy).IsRequired().HasMaxLength(128);
            entity.HasOne<Group>().WithMany().HasForeignKey("GroupId");
            entity.HasIndex(e => e.GroupId);
        });

        // LocationUpdate configuration
        modelBuilder.Entity<LocationUpdate>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne<GroupMember>().WithMany().HasForeignKey("MemberId");
            entity.HasIndex(e => new { e.MemberId, e.Timestamp }).IsDescending(false, true);
        });
    }
}
