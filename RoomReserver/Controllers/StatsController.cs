using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoomReserver.Auth;
using RoomReserver.Data;
using RoomReserver.Models;
using RoomReserver.ViewModels;

namespace RoomReserver.Controllers;

[Authorize(Policy = Policies.StaffOnly)]
public class StatsController : Controller
{
    private readonly AppDbContext _db;

    public StatsController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;

        var model = new StatsViewModel
        {
            TotalRooms = await _db.Rooms.CountAsync(),
            TotalBookings = await _db.Bookings.CountAsync(),

            UpcomingApproved = await _db.Bookings
                .CountAsync(b => b.Status == BookingStatus.Approved && b.Date >= today),

            ByStatus = await _db.Bookings
                .GroupBy(b => b.Status)
                .Select(g => new StatusCount { Status = g.Key, Count = g.Count() })
                .OrderByDescending(s => s.Count)
                .ToListAsync(),

            BusiestRooms = await _db.Bookings
                .Where(b => b.Status == BookingStatus.Pending || b.Status == BookingStatus.Approved)
                .GroupBy(b => new { b.Room!.Code, b.Room.Name })
                .Select(g => new RoomCount { Code = g.Key.Code, Name = g.Key.Name, Bookings = g.Count() })
                .OrderByDescending(r => r.Bookings)
                .Take(5)
                .ToListAsync(),

            ByBuilding = await _db.Buildings
                .OrderBy(b => b.Name)
                .Select(b => new BuildingCount
                {
                    Name = b.Name,
                    Rooms = b.Rooms.Count,
                    Seats = b.Rooms.Sum(r => r.Capacity)
                })
                .ToListAsync()
        };

        return View(model);
    }
}
