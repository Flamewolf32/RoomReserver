using Microsoft.AspNetCore.Mvc;
using RoomReserver.Controllers;
using RoomReserver.Models;
using RoomReserver.ViewModels;

namespace RoomReserver.Tests.Unit;

public class StatsControllerTests
{
    private static Booking NewBooking(int roomId, BookingStatus status) => new()
    {
        RoomId = roomId,
        UserId = "student-1",
        Date = DateTime.Today.AddDays(1),
        StartTime = TimeSpan.FromHours(9),
        EndTime = TimeSpan.FromHours(10),
        Purpose = "Test",
        Status = status
    };

    [Fact]
    public async Task Index_CountsRoomsAndBookingsByStatus()
    {
        using var db = TestDb.Create();
        db.Bookings.AddRange(
            NewBooking(1, BookingStatus.Approved),
            NewBooking(1, BookingStatus.Pending),
            NewBooking(2, BookingStatus.Approved),
            NewBooking(3, BookingStatus.Cancelled));
        await db.SaveChangesAsync();

        var result = await new StatsController(db).Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<StatsViewModel>(view.Model);
        Assert.Equal(21, model.TotalRooms);
        Assert.Equal(4, model.TotalBookings);
        Assert.Equal(2, model.UpcomingApproved);
        Assert.Equal(2, model.ByStatus.Single(s => s.Status == BookingStatus.Approved).Count);
    }

    [Fact]
    public async Task Index_BusiestRoomsIgnoresCancelledBookings()
    {
        using var db = TestDb.Create();
        db.Bookings.AddRange(
            NewBooking(1, BookingStatus.Approved),
            NewBooking(1, BookingStatus.Pending),
            NewBooking(3, BookingStatus.Cancelled),
            NewBooking(3, BookingStatus.Cancelled),
            NewBooking(3, BookingStatus.Cancelled));
        await db.SaveChangesAsync();

        var result = await new StatsController(db).Index();

        var model = Assert.IsType<StatsViewModel>(Assert.IsType<ViewResult>(result).Model);
        var top = model.BusiestRooms.First();
        Assert.Equal("BLK-01", top.Code);
        Assert.Equal(2, top.Bookings);
        Assert.DoesNotContain(model.BusiestRooms, r => r.Code == "BLK-03");
    }
}
