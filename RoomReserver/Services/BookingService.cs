using Microsoft.EntityFrameworkCore;
using RoomReserver.Data;
using RoomReserver.Models;
using RoomReserver.ViewModels;

namespace RoomReserver.Services;

public class BookingService : IBookingService
{
    private readonly AppDbContext _db;
    private readonly ILogger<BookingService> _logger;

    public BookingService(AppDbContext db, ILogger<BookingService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public static bool Overlaps(TimeSpan aStart, TimeSpan aEnd, TimeSpan bStart, TimeSpan bEnd) =>
        aStart < bEnd && bStart < aEnd;

    public async Task<List<Booking>> GetForUserAsync(string userId)
    {
        return await _db.Bookings
            .Include(b => b.Room).ThenInclude(r => r!.Building)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.Date)
            .ThenBy(b => b.StartTime)
            .ToListAsync();
    }

    public async Task<BookingResult> CreateAsync(string userId, BookingFormViewModel form)
    {
        if (form.Date is null || form.StartTime is null || form.EndTime is null)
        {
            return BookingResult.Fail("Pick a date, a start time and an end time.");
        }

        var date = form.Date.Value.Date;
        var start = form.StartTime.Value;
        var end = form.EndTime.Value;

        if (end <= start)
        {
            return BookingResult.Fail("The end time must be after the start time.");
        }

        var roomExists = await _db.Rooms.AnyAsync(r => r.Id == form.RoomId);
        if (!roomExists)
        {
            return BookingResult.Fail("That room doesn't exist.");
        }

        var clash = await _db.Bookings.AnyAsync(b =>
            b.RoomId == form.RoomId
            && b.Date == date
            && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Approved)
            && b.StartTime < end
            && start < b.EndTime);

        if (clash)
        {
            return BookingResult.Fail("That room is already booked for part of that time. Pick another time or room.");
        }

        var booking = new Booking
        {
            RoomId = form.RoomId,
            UserId = userId,
            Date = date,
            StartTime = start,
            EndTime = end,
            Purpose = form.Purpose.Trim(),
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.Now
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        _logger.LogInformation("User {UserId} requested room {RoomId} on {Date:d} {Start}-{End}",
            userId, form.RoomId, date, start, end);

        return BookingResult.Ok(booking);
    }

    public async Task<bool> CancelAsync(int bookingId, string userId)
    {
        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);
        if (booking is null || booking.Status != BookingStatus.Pending)
        {
            return false;
        }

        booking.Status = BookingStatus.Cancelled;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SetStatusAsync(int bookingId, BookingStatus status)
    {
        var booking = await _db.Bookings.FindAsync(bookingId);
        if (booking is null || booking.Status != BookingStatus.Pending)
        {
            return false;
        }

        booking.Status = status;
        await _db.SaveChangesAsync();
        _logger.LogInformation("Booking {BookingId} set to {Status}", bookingId, status);
        return true;
    }
}
