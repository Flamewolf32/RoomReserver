using RoomReserver.Models;
using RoomReserver.ViewModels;

namespace RoomReserver.Services;

public interface IBookingService
{
    Task<List<Booking>> GetForUserAsync(string userId);
    Task<BookingResult> CreateAsync(string userId, BookingFormViewModel form);
    Task<bool> CancelAsync(int bookingId, string userId);
    Task<bool> SetStatusAsync(int bookingId, BookingStatus status);
}

public record BookingResult(bool Succeeded, string? Error, Booking? Booking)
{
    public static BookingResult Ok(Booking booking) => new(true, null, booking);
    public static BookingResult Fail(string error) => new(false, error, null);
}
