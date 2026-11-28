using RoomReserver.Models;

namespace RoomReserver.ViewModels;

public class CapacityReportViewModel
{
    public int MinCapacity { get; set; }
    public List<Room> RawSqlRooms { get; set; } = new();
    public List<Room> LinqRooms { get; set; } = new();
}
