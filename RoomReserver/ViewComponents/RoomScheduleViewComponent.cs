using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoomReserver.Data;
using RoomReserver.Models;

namespace RoomReserver.ViewComponents;

public class RoomScheduleViewComponent : ViewComponent
{
    private readonly AppDbContext _db;

    public RoomScheduleViewComponent(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IViewComponentResult> InvokeAsync(int roomId, int take = 5)
    {
        var today = DateTime.Today;

        var upcoming = await _db.Bookings
            .Where(b => b.RoomId == roomId
                        && b.Date >= today
                        && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Approved))
            .OrderBy(b => b.Date).ThenBy(b => b.StartTime)
            .Take(take)
            .ToListAsync();

        return View(upcoming);
    }
}
