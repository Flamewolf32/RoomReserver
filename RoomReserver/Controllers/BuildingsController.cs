using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoomReserver.Auth;
using RoomReserver.Data;
using RoomReserver.Models;

namespace RoomReserver.Controllers;

[Authorize(Roles = Roles.Staff)]
public class BuildingsController : Controller
{
    private readonly AppDbContext _db;
    private readonly ILogger<BuildingsController> _logger;

    public BuildingsController(AppDbContext db, ILogger<BuildingsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var buildings = await _db.Buildings
            .Include(b => b.Rooms)
            .OrderBy(b => b.Name)
            .ToListAsync();

        return View(buildings);
    }

    public IActionResult Create()
    {
        return View(new Building());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Location")] Building building)
    {
        if (!ModelState.IsValid)
        {
            return View(building);
        }

        _db.Buildings.Add(building);
        if (!await TrySaveAsync(building))
        {
            return View(building);
        }

        TempData["Message"] = $"{building.Name} was added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var building = await _db.Buildings.FindAsync(id);
        return building is null ? NotFound() : View(building);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Location")] Building input)
    {
        if (id != input.Id)
        {
            return NotFound();
        }

        var building = await _db.Buildings.FindAsync(id);
        if (building is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        building.Name = input.Name;
        building.Location = input.Location;

        if (!await TrySaveAsync(building))
        {
            return View(input);
        }

        TempData["Message"] = $"{building.Name} was updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> TrySaveAsync(Building building)
    {
        try
        {
            await _db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            _logger.LogWarning(ex, "Duplicate building name {Name}", building.Name);
            ModelState.AddModelError(nameof(Building.Name), $"There is already a building called {building.Name}.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while saving building {Name}", building.Name);
            ModelState.AddModelError(string.Empty, "The building couldn't be saved. Please try again.");
        }

        _db.ChangeTracker.Clear();
        return false;
    }
}
