using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoomReserver.Auth;
using RoomReserver.Data;
using RoomReserver.Models;
using RoomReserver.ViewModels;

namespace RoomReserver.Controllers;

public class RoomsController : Controller
{
    private readonly AppDbContext _db;
    private readonly ILogger<RoomsController> _logger;

    public RoomsController(AppDbContext db, ILogger<RoomsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? search, int? buildingId, int? minCapacity, string sort = "code")
    {
        return View(await SearchRoomsAsync(search, buildingId, minCapacity, sort));
    }

    [AllowAnonymous]
    public async Task<IActionResult> ByBuilding(int buildingId, string sort)
    {
        if (!await _db.Buildings.AnyAsync(b => b.Id == buildingId))
        {
            return NotFound();
        }

        return View("Index", await SearchRoomsAsync(null, buildingId, null, sort));
    }

    private async Task<List<Room>> SearchRoomsAsync(string? search, int? buildingId, int? minCapacity, string sort)
    {
        IQueryable<Room> rooms = _db.Rooms.Include(r => r.Building);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            rooms = rooms.Where(r => r.Code.Contains(term) || r.Name.Contains(term));
        }

        if (buildingId.HasValue)
        {
            rooms = rooms.Where(r => r.BuildingId == buildingId.Value);
        }

        if (minCapacity.HasValue)
        {
            rooms = rooms.Where(r => r.Capacity >= minCapacity.Value);
        }

        rooms = sort switch
        {
            "name" => rooms.OrderBy(r => r.Name),
            "capacity" => rooms.OrderBy(r => r.Capacity),
            "capacity_desc" => rooms.OrderByDescending(r => r.Capacity),
            _ => rooms.OrderBy(r => r.Code)
        };

        ViewBag.Buildings = new SelectList(await _db.Buildings.OrderBy(b => b.Name).ToListAsync(), "Id", "Name", buildingId);
        ViewData["Search"] = search;
        ViewData["MinCapacity"] = minCapacity;
        ViewData["CurrentSort"] = sort;
        ViewBag.SortOptions = new SelectList(new[]
        {
            new { Value = "code", Text = "Sort: code" },
            new { Value = "name", Text = "Sort: name" },
            new { Value = "capacity", Text = "Seats: low to high" },
            new { Value = "capacity_desc", Text = "Seats: high to low" }
        }, "Value", "Text", sort);

        return await rooms.ToListAsync();
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var room = await _db.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        return View(room);
    }

    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<IActionResult> Create()
    {
        await LoadBuildingsAsync(null);
        return View(new Room { Capacity = 4 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<IActionResult> Create([Bind("Code,Name,Capacity,HasProjector,BuildingId")] Room room)
    {
        if (!ModelState.IsValid)
        {
            await LoadBuildingsAsync(room.BuildingId);
            return View(room);
        }

        _db.Rooms.Add(room);
        if (!await TrySaveAsync(room))
        {
            await LoadBuildingsAsync(room.BuildingId);
            return View(room);
        }

        TempData["Message"] = $"Room {room.Code} was added.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<IActionResult> Edit(int id)
    {
        var room = await _db.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        await LoadBuildingsAsync(room.BuildingId);
        return View(room);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Code,Name,Capacity,HasProjector,BuildingId")] Room input)
    {
        if (id != input.Id)
        {
            return NotFound();
        }

        var room = await _db.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await LoadBuildingsAsync(input.BuildingId);
            return View(input);
        }

        room.Code = input.Code;
        room.Name = input.Name;
        room.Capacity = input.Capacity;
        room.HasProjector = input.HasProjector;
        room.BuildingId = input.BuildingId;

        if (!await TrySaveAsync(room))
        {
            await LoadBuildingsAsync(input.BuildingId);
            return View(input);
        }

        TempData["Message"] = $"Room {room.Code} was updated.";
        return RedirectToAction(nameof(Details), new { id = room.Id });
    }

    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await _db.Rooms.Include(r => r.Building).FirstOrDefaultAsync(r => r.Id == id);
        if (room is null)
        {
            return NotFound();
        }

        return View(room);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var room = await _db.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        if (await _db.Bookings.AnyAsync(b => b.RoomId == id))
        {
            TempData["Error"] = $"Room {room.Code} has bookings, so it can't be deleted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _db.Rooms.Remove(room);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not delete room {RoomId}", id);
            TempData["Error"] = "The room couldn't be deleted. Please try again.";
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Message"] = $"Room {room.Code} was deleted.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<IActionResult> CapacityReport(int minCapacity = 10)
    {
        var fromSql = await _db.Rooms
            .FromSql($"SELECT * FROM Rooms WHERE Capacity >= {minCapacity}")
            .OrderByDescending(r => r.Capacity)
            .ToListAsync();

        var fromLinq = await _db.Rooms
            .Where(r => r.Capacity >= minCapacity)
            .OrderByDescending(r => r.Capacity)
            .ToListAsync();

        return View(new CapacityReportViewModel
        {
            MinCapacity = minCapacity,
            RawSqlRooms = fromSql,
            LinqRooms = fromLinq
        });
    }

    private async Task<bool> TrySaveAsync(Room room)
    {
        try
        {
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            _logger.LogWarning(ex, "Duplicate room code {Code}", room.Code);
            ModelState.AddModelError(nameof(Room.Code), $"A room with the code {room.Code} already exists.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while saving room {Code}", room.Code);
            ModelState.AddModelError(string.Empty, "The room couldn't be saved. Please try again.");
        }

        _db.ChangeTracker.Clear();
        return false;
    }

    private async Task LoadBuildingsAsync(int? selectedId)
    {
        ViewBag.BuildingList = new SelectList(
            await _db.Buildings.OrderBy(b => b.Name).ToListAsync(), "Id", "Name", selectedId);
    }
}
