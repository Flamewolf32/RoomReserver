using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoomReserver.Auth;
using RoomReserver.Data;
using RoomReserver.Dtos;
using RoomReserver.Filters;
using RoomReserver.Models;

namespace RoomReserver.Controllers.Api;

[ApiController]
[Route("api/rooms")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[ServiceFilter(typeof(ApiExceptionFilter))]
public class RoomsApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<RoomsApiController> _logger;
    private readonly IWebHostEnvironment _env;

    public RoomsApiController(AppDbContext db, ILogger<RoomsApiController> logger, IWebHostEnvironment env)
    {
        _db = db;
        _logger = logger;
        _env = env;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<RoomDto>>> GetAll(string? search)
    {
        IQueryable<Room> rooms = _db.Rooms.Include(r => r.Building);

        if (!string.IsNullOrWhiteSpace(search))
        {
            rooms = rooms.Where(r => r.Code.Contains(search) || r.Name.Contains(search));
        }

        var list = await rooms.OrderBy(r => r.Code).ToListAsync();
        return Ok(list.Select(ToDto));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<RoomDto>> GetById(int id)
    {
        var room = await _db.Rooms.Include(r => r.Building).FirstOrDefaultAsync(r => r.Id == id);
        if (room is null)
        {
            return NotFound();
        }

        return Ok(ToDto(room));
    }

    [HttpPost]
    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<ActionResult<RoomDto>> Create(RoomWriteDto dto)
    {
        var building = await _db.Buildings.FindAsync(dto.BuildingId);
        if (building is null)
        {
            ModelState.AddModelError(nameof(dto.BuildingId), "That building doesn't exist.");
            return ValidationProblem(ModelState);
        }

        var room = new Room
        {
            Code = dto.Code,
            Name = dto.Name,
            Capacity = dto.Capacity,
            HasProjector = dto.HasProjector,
            BuildingId = dto.BuildingId,
            Building = building
        };

        _db.Rooms.Add(room);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            _logger.LogWarning(ex, "API: duplicate room code {Code}", dto.Code);
            return Conflict(new { message = $"A room with the code {dto.Code} already exists." });
        }

        return CreatedAtAction(nameof(GetById), new { id = room.Id }, ToDto(room));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<IActionResult> Update(int id, RoomWriteDto dto)
    {
        var room = await _db.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        if (!await _db.Buildings.AnyAsync(b => b.Id == dto.BuildingId))
        {
            ModelState.AddModelError(nameof(dto.BuildingId), "That building doesn't exist.");
            return ValidationProblem(ModelState);
        }

        room.Code = dto.Code;
        room.Name = dto.Name;
        room.Capacity = dto.Capacity;
        room.HasProjector = dto.HasProjector;
        room.BuildingId = dto.BuildingId;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            _logger.LogWarning(ex, "API: duplicate room code {Code}", dto.Code);
            return Conflict(new { message = $"A room with the code {dto.Code} already exists." });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.StaffOnly)]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await _db.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        if (await _db.Bookings.AnyAsync(b => b.RoomId == id))
        {
            return Conflict(new { message = $"Room {room.Code} has bookings, so it can't be deleted." });
        }

        _db.Rooms.Remove(room);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("error-test")]
    [AllowAnonymous]
    public IActionResult ErrorTest()
    {
        if (!_env.IsDevelopment())
        {
            return NotFound();
        }

        throw new InvalidOperationException("Test crash to show the API exception filter.");
    }

    private static RoomDto ToDto(Room room) => new()
    {
        Id = room.Id,
        Code = room.Code,
        Name = room.Name,
        Capacity = room.Capacity,
        HasProjector = room.HasProjector,
        BuildingId = room.BuildingId,
        BuildingName = room.Building?.Name ?? string.Empty
    };
}
