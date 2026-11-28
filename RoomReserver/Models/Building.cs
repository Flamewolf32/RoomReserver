using System.ComponentModel.DataAnnotations;

namespace RoomReserver.Models;

public class Building
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Give the building a name.")]
    [StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string Location { get; set; } = string.Empty;

    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}
