using RoomReserver.Models;

namespace RoomReserver.ViewModels;

public class StatsViewModel
{
    public int TotalRooms { get; set; }
    public int TotalBookings { get; set; }
    public int UpcomingApproved { get; set; }
    public List<StatusCount> ByStatus { get; set; } = new();
    public List<RoomCount> BusiestRooms { get; set; } = new();
    public List<BuildingCount> ByBuilding { get; set; } = new();
}

public class StatusCount
{
    public BookingStatus Status { get; set; }
    public int Count { get; set; }
}

public class RoomCount
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Bookings { get; set; }
}

public class BuildingCount
{
    public string Name { get; set; } = string.Empty;
    public int Rooms { get; set; }
    public int Seats { get; set; }
}
