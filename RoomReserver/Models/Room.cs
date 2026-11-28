using System.ComponentModel.DataAnnotations;

namespace RoomReserver.Models;

public class Room
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter a room code.")]
    [StringLength(12)]
    [RegularExpression(@"^[A-Z]{2,4}-\d{1,4}$",
        ErrorMessage = "Use a code like BLK-01: 2 to 4 capital letters, a dash, then numbers.")]
    [Display(Name = "Room code")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(60, MinimumLength = 3)]
    [Display(Name = "Room name")]
    public string Name { get; set; } = string.Empty;

    [Range(1, 200, ErrorMessage = "Capacity must be between 1 and 200 seats.")]
    [Display(Name = "Seats")]
    public int Capacity { get; set; }

    [Display(Name = "Has projector")]
    public bool HasProjector { get; set; }

    [Display(Name = "Building")]
    [Range(1, int.MaxValue, ErrorMessage = "Choose a building.")]
    public int BuildingId { get; set; }

    public virtual Building? Building { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
