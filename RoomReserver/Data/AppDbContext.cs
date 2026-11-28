using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RoomReserver.Models;

namespace RoomReserver.Data;

public class AppDbContext : IdentityDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Building>().HasIndex(b => b.Name).IsUnique();
        builder.Entity<Room>().HasIndex(r => r.Code).IsUnique();

        builder.Entity<Room>()
            .HasOne(r => r.Building)
            .WithMany(b => b.Rooms)
            .HasForeignKey(r => r.BuildingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Booking>()
            .HasOne(b => b.Room)
            .WithMany(r => r.Bookings)
            .HasForeignKey(b => b.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Booking>()
            .HasOne(b => b.User)
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Booking>()
            .Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        const string Main = "Main Campus, 137 Mountain View Ave";
        builder.Entity<Building>().HasData(
            new Building { Id = 1, Name = "Block A", Location = Main + " (technology)" },
            new Building { Id = 2, Name = "Block B", Location = Main + " (science)" },
            new Building { Id = 3, Name = "Technical Workshops", Location = Main },
            new Building { Id = 4, Name = "Wesley Powell Learning Resource Centre", Location = Main + " (library)" },
            new Building { Id = 5, Name = "Student Services", Location = Main },
            new Building { Id = 6, Name = "Clubs and Recreation", Location = Main });

        builder.Entity<Room>().HasData(
            new Room { Id = 1, Code = "BLK-01", Name = "Computer Lab 01", Capacity = 30, HasProjector = true, BuildingId = 1 },
            new Room { Id = 2, Code = "BLK-02", Name = "Computer Lab 02", Capacity = 30, HasProjector = true, BuildingId = 1 },
            new Room { Id = 3, Code = "BLK-03", Name = "Networking Lab 03", Capacity = 24, HasProjector = true, BuildingId = 1 },
            new Room { Id = 4, Code = "BLK-04", Name = "Electronics Lab 04", Capacity = 20, HasProjector = true, BuildingId = 1 },
            new Room { Id = 5, Code = "BLK-05", Name = "E-Learning Lab", Capacity = 35, HasProjector = true, BuildingId = 1 },
            new Room { Id = 6, Code = "BKB-01", Name = "Biology Lab 01", Capacity = 24, HasProjector = true, BuildingId = 2 },
            new Room { Id = 7, Code = "BKB-02", Name = "Chemistry Lab 02", Capacity = 24, HasProjector = false, BuildingId = 2 },
            new Room { Id = 8, Code = "BKB-03", Name = "Physics Lab 03", Capacity = 24, HasProjector = true, BuildingId = 2 },
            new Room { Id = 9, Code = "BKB-04", Name = "General Science Lab 04", Capacity = 30, HasProjector = true, BuildingId = 2 },
            new Room { Id = 10, Code = "WSH-01", Name = "Woodwork Shop", Capacity = 16, HasProjector = false, BuildingId = 3 },
            new Room { Id = 11, Code = "WSH-02", Name = "Auto Mechanic Garage", Capacity = 12, HasProjector = false, BuildingId = 3 },
            new Room { Id = 12, Code = "LRC-01", Name = "Library Study Room 1", Capacity = 6, HasProjector = false, BuildingId = 4 },
            new Room { Id = 13, Code = "LRC-02", Name = "Library Study Room 2", Capacity = 8, HasProjector = true, BuildingId = 4 },
            new Room { Id = 14, Code = "SSV-01", Name = "Guidance Counsellor Room 1", Capacity = 3, HasProjector = false, BuildingId = 5 },
            new Room { Id = 15, Code = "SSV-02", Name = "Guidance Counsellor Room 2", Capacity = 3, HasProjector = false, BuildingId = 5 },
            new Room { Id = 16, Code = "SSV-03", Name = "Student Finance Office 1", Capacity = 4, HasProjector = false, BuildingId = 5 },
            new Room { Id = 17, Code = "SSV-04", Name = "Student Finance Office 2", Capacity = 4, HasProjector = false, BuildingId = 5 },
            new Room { Id = 18, Code = "CLB-01", Name = "Club Room 1", Capacity = 30, HasProjector = false, BuildingId = 6 },
            new Room { Id = 19, Code = "CLB-02", Name = "Club Room 2", Capacity = 30, HasProjector = false, BuildingId = 6 },
            new Room { Id = 20, Code = "CLB-03", Name = "Club Room 3", Capacity = 40, HasProjector = true, BuildingId = 6 },
            new Room { Id = 21, Code = "TEN-01", Name = "Tennis Court (I WISH we had)", Capacity = 4, HasProjector = false, BuildingId = 6 });
    }
}
