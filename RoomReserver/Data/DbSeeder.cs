using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RoomReserver.Models;

namespace RoomReserver.Data;

public static class DbSeeder
{
    public static async Task MigrateAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();

        if (db.Database.IsRelational())
        {
            if (!db.Database.GetMigrations().Any())
            {
                throw new InvalidOperationException(
                    "There are no migrations yet. In the Package Manager Console run: " +
                    "Add-Migration InitialCreate, then Update-Database. See the README.");
            }

            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }
    }

    public static async Task SeedSampleBookingsAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var config = services.GetRequiredService<IConfiguration>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();

        if (await db.Bookings.AnyAsync())
        {
            return;
        }

        var studentEmail = config["SeedStudent:Email"];
        var student = studentEmail is null ? null : await users.FindByEmailAsync(studentEmail);
        if (student is null)
        {
            return;
        }

        var today = DateTime.Today;
        db.Bookings.AddRange(
            new Booking
            {
                RoomId = 1, UserId = student.Id, Date = today.AddDays(1),
                StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(12, 0, 0),
                Purpose = "Web Development II group project", Status = BookingStatus.Pending
            },
            new Booking
            {
                RoomId = 12, UserId = student.Id, Date = today.AddDays(2),
                StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(14, 30, 0),
                Purpose = "Study group", Status = BookingStatus.Approved
            },
            new Booking
            {
                RoomId = 7, UserId = student.Id, Date = today.AddDays(-3),
                StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(10, 0, 0),
                Purpose = "Chemistry practical revision", Status = BookingStatus.Approved
            });

        await db.SaveChangesAsync();
    }
}
