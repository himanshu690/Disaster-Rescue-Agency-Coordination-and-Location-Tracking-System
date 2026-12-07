using DisasterResponse.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DisasterResponse.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<RescueAgency> RescueAgencies => Set<RescueAgency>();
    public DbSet<DisasterIncident> DisasterIncidents => Set<DisasterIncident>();
    public DbSet<IncidentCoordination> IncidentCoordinations => Set<IncidentCoordination>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Role).HasConversion<string>();
        });

        modelBuilder.Entity<RescueAgency>(entity =>
        {
            entity.Property(a => a.VerificationStatus).HasConversion<string>();
            entity.Property(a => a.AvailabilityStatus).HasConversion<string>();
            entity.HasOne(a => a.User)
                  .WithOne(u => u.RescueAgency)
                  .HasForeignKey<RescueAgency>(a => a.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DisasterIncident>(entity =>
        {
            entity.Property(i => i.Severity).HasConversion<string>();
            entity.Property(i => i.Status).HasConversion<string>();
        });

        modelBuilder.Entity<IncidentCoordination>(entity =>
        {
            entity.Property(c => c.Status).HasConversion<string>();
            entity.HasOne(c => c.Incident)
                  .WithMany(i => i.Coordinations)
                  .HasForeignKey(c => c.IncidentId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.Agency)
                  .WithMany(a => a.Coordinations)
                  .HasForeignKey(c => c.AgencyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
