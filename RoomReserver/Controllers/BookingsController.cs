using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoomReserver.Auth;
using RoomReserver.Data;
using RoomReserver.Models;
using RoomReserver.Services;
using RoomReserver.ViewModels;

namespace RoomReserver.Controllers;

[Authorize]
public class BookingsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IBookingService _bookings;

    public BookingsController(AppDbContext db, IBookingService bookings)
    {
        _db = db;
        _bookings = bookings;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<IActionResult> Index(BookingStatus? status)
    {
        var query = _db.Bookings
            .Include(b => b.Room).ThenInclude(r => r!.Building)
            .Include(b => b.User)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        ViewData["Status"] = status;
        return View(await query.OrderBy(b => b.Date).ThenBy(b => b.StartTime).ToListAsync());
    }

    [Authorize(Policy = Policies.CanBook)]
    public async Task<IActionResult> Mine()
    {
        return View(await _bookings.GetForUserAsync(CurrentUserId));
    }

    public async Task<IActionResult> Details(int id)
    {
        var booking = await _db.Bookings.FindAsync(id);
        if (booking is null)
        {
            return NotFound();
        }

        if (booking.UserId != CurrentUserId && !User.IsInRole(Roles.Staff))
        {
            return Forbid();
        }

        return View(booking);
    }

    [Authorize(Policy = Policies.CanBook)]
    public async Task<IActionResult> Create(int? roomId)
    {
        await LoadRoomsAsync(roomId);
        return View(new BookingFormViewModel
        {
            RoomId = roomId ?? 0,
            Date = DateTime.Today.AddDays(1),
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(10, 0, 0)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Policies.CanBook)]
    public async Task<IActionResult> Create(BookingFormViewModel form)
    {
        if (ModelState.IsValid)
        {
            var result = await _bookings.CreateAsync(CurrentUserId, form);
            if (result.Succeeded)
            {
                TempData["Message"] = "Booking request sent. Staff will approve or reject it.";
                return RedirectToAction(nameof(Mine));
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        await LoadRoomsAsync(form.RoomId);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Policies.CanBook)]
    public async Task<IActionResult> Cancel(int id)
    {
        if (await _bookings.CancelAsync(id, CurrentUserId))
        {
            TempData["Message"] = "Your booking was cancelled.";
        }
        else
        {
            TempData["Error"] = "Only your own pending bookings can be cancelled.";
        }

        return RedirectToAction(nameof(Mine));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Policies.StaffOnly)]
    public Task<IActionResult> Approve(int id) => ChangeStatusAsync(id, BookingStatus.Approved);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Policies.StaffOnly)]
    public Task<IActionResult> Reject(int id) => ChangeStatusAsync(id, BookingStatus.Rejected);

    private async Task<IActionResult> ChangeStatusAsync(int id, BookingStatus status)
    {
        if (await _bookings.SetStatusAsync(id, status))
        {
            TempData["Message"] = $"Booking #{id} was {status.ToString().ToLower()}.";
        }
        else
        {
            TempData["Error"] = $"Booking #{id} isn't pending any more.";
        }

        return RedirectToAction(nameof(Index), new { status = BookingStatus.Pending });
    }

    private async Task LoadRoomsAsync(int? selectedId)
    {
        var rooms = await _db.Rooms
            .Include(r => r.Building)
            .OrderBy(r => r.Code)
            .ToListAsync();

        var items = rooms.Select(r => new
        {
            r.Id,
            Label = $"{r.Code} - {r.Name} ({r.Capacity} seats, {r.Building?.Name})"
        });

        ViewBag.Rooms = new SelectList(items, "Id", "Label", selectedId);
    }
}
