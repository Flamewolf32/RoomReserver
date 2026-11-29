using Microsoft.Extensions.Logging.Abstractions;
using RoomReserver.Models;
using RoomReserver.Services;
using RoomReserver.ViewModels;

namespace RoomReserver.Tests.Unit;

public class BookingServiceTests
{
    private static BookingService CreateService(out RoomReserver.Data.AppDbContext db)
    {
        db = TestDb.Create();
        return new BookingService(db, NullLogger<BookingService>.Instance);
    }

    private static BookingFormViewModel Form(int roomId, int startHour, int endHour) => new()
    {
        RoomId = roomId,
        Date = DateTime.Today.AddDays(1),
        StartTime = TimeSpan.FromHours(startHour),
        EndTime = TimeSpan.FromHours(endHour),
        Purpose = "Study group"
    };

    [Theory]
    [InlineData(9, 10, 9, 10, true)]
    [InlineData(9, 11, 10, 12, true)]
    [InlineData(9, 12, 10, 11, true)]
    [InlineData(9, 10, 10, 11, false)]
    [InlineData(13, 14, 9, 10, false)]
    public void Overlaps_FindsClashingTimeSlots(int aStart, int aEnd, int bStart, int bEnd, bool expected)
    {
        var result = BookingService.Overlaps(
            TimeSpan.FromHours(aStart), TimeSpan.FromHours(aEnd),
            TimeSpan.FromHours(bStart), TimeSpan.FromHours(bEnd));

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task CreateAsync_WhenRoomIsFree_SavesPendingBooking()
    {
        var service = CreateService(out var db);

        var result = await service.CreateAsync("student-1", Form(roomId: 1, startHour: 10, endHour: 11));

        Assert.True(result.Succeeded);
        var saved = Assert.Single(db.Bookings);
        Assert.Equal(BookingStatus.Pending, saved.Status);
        Assert.Equal("student-1", saved.UserId);
    }

    [Fact]
    public async Task CreateAsync_WhenTimeClashes_FailsWithMessage()
    {
        var service = CreateService(out var db);
        db.Bookings.Add(new Booking
        {
            RoomId = 1, UserId = "someone-else", Date = DateTime.Today.AddDays(1),
            StartTime = TimeSpan.FromHours(10), EndTime = TimeSpan.FromHours(12),
            Purpose = "Already booked", Status = BookingStatus.Approved
        });
        await db.SaveChangesAsync();

        var result = await service.CreateAsync("student-1", Form(roomId: 1, startHour: 11, endHour: 13));

        Assert.False(result.Succeeded);
        Assert.Contains("already booked", result.Error);
        Assert.Single(db.Bookings);
    }

    [Fact]
    public async Task CreateAsync_WhenRoomDoesNotExist_Fails()
    {
        var service = CreateService(out _);

        var result = await service.CreateAsync("student-1", Form(roomId: 999, startHour: 10, endHour: 11));

        Assert.False(result.Succeeded);
        Assert.Equal("That room doesn't exist.", result.Error);
    }

    [Fact]
    public async Task CancelAsync_SomeoneElsesBooking_ReturnsFalse()
    {
        var service = CreateService(out var db);
        var booking = new Booking
        {
            RoomId = 1, UserId = "owner", Date = DateTime.Today.AddDays(1),
            StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(10), Purpose = "Mine"
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        var cancelled = await service.CancelAsync(booking.Id, "not-the-owner");

        Assert.False(cancelled);
        Assert.Equal(BookingStatus.Pending, booking.Status);
    }
}
