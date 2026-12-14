using Microsoft.EntityFrameworkCore;
using SmartParking.Server.Models;

namespace SmartParking.Server.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<ParkingSlot> ParkingSlots => Set<ParkingSlot>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(150);
            entity.Property(u => u.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<ParkingSlot>(entity =>
        {
            entity.HasIndex(p => p.SlotNumber).IsUnique();
            entity.Property(p => p.SlotNumber).IsRequired().HasMaxLength(20);
            entity.Property(p => p.Status).HasConversion<string>();
        });

        modelBuilder.Entity<Reservation>(entity =>
        {
            entity.Property(r => r.Status).HasConversion<string>();

            entity.HasOne(r => r.User)
                  .WithMany(u => u.Reservations)
                  .HasForeignKey(r => r.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.ParkingSlot)
                  .WithMany(p => p.Reservations)
                  .HasForeignKey(r => r.ParkingSlotId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Prevent double booking at the SQLite database level:
            // Only ONE Active reservation is allowed per ParkingSlotId.
            entity.HasIndex(r => r.ParkingSlotId)
                  .IsUnique()
                  .HasFilter("\"Status\" = 'Active'");
        });
    }
}
