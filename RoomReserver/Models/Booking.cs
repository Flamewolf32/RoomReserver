using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace RoomReserver.Models;

public enum BookingStatus
{
    Pending,
    Approved,
    Rejected,
    Cancelled
}

public class Booking
{
    public int Id { get; set; }

    [Display(Name = "Room")]
    public int RoomId { get; set; }

    public virtual Room? Room { get; set; }

    public string UserId { get; set; } = string.Empty;

    public virtual IdentityUser? User { get; set; }

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:ddd d MMM yyyy}")]
    public DateTime Date { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "Start")]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}")]
    public TimeSpan StartTime { get; set; }

    [DataType(DataType.Time)]
    [Display(Name = "End")]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}")]
    public TimeSpan EndTime { get; set; }

    [Required]
    [StringLength(200)]
    public string Purpose { get; set; } = string.Empty;

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    [Display(Name = "Requested on")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
