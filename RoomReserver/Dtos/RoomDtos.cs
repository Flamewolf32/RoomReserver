using System.ComponentModel.DataAnnotations;

namespace RoomReserver.Dtos;

public class RoomDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public bool HasProjector { get; set; }
    public int BuildingId { get; set; }
    public string BuildingName { get; set; } = string.Empty;
}

public class RoomWriteDto
{
    [Required]
    [StringLength(12)]
    [RegularExpression(@"^[A-Z]{2,4}-\d{1,4}$", ErrorMessage = "Use a code like BLK-01.")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(60, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 200)]
    public int Capacity { get; set; }

    public bool HasProjector { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Give a buildingId.")]
    public int BuildingId { get; set; }
}
