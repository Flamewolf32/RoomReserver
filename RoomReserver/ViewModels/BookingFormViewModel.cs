using System.ComponentModel.DataAnnotations;
using RoomReserver.Validation;

namespace RoomReserver.ViewModels;

public class BookingFormViewModel : IValidatableObject
{
    public static readonly TimeSpan Opens = new(7, 0, 0);
    public static readonly TimeSpan Closes = new(22, 0, 0);

    [Display(Name = "Room")]
    [Range(1, int.MaxValue, ErrorMessage = "Choose a room.")]
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Pick a date.")]
    [DataType(DataType.Date)]
    [NotInPast]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Pick a start time.")]
    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}", ApplyFormatInEditMode = true)]
    [Display(Name = "Start time")]
    public TimeSpan? StartTime { get; set; }

    [Required(ErrorMessage = "Pick an end time.")]
    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}", ApplyFormatInEditMode = true)]
    [Display(Name = "End time")]
    public TimeSpan? EndTime { get; set; }

    [Required(ErrorMessage = "Say what the room is for.")]
    [StringLength(200, MinimumLength = 3)]
    public string Purpose { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartTime.HasValue && EndTime.HasValue)
        {
            if (EndTime <= StartTime)
            {
                yield return new ValidationResult("The end time must be after the start time.", new[] { nameof(EndTime) });
            }

            if (StartTime < Opens || EndTime > Closes)
            {
                yield return new ValidationResult("Rooms can only be booked between 07:00 and 22:00.", new[] { nameof(StartTime) });
            }
        }

        if (Date.HasValue && StartTime.HasValue && Date.Value.Date == DateTime.Today && StartTime.Value < DateTime.Now.TimeOfDay)
        {
            yield return new ValidationResult("That start time has already passed today.", new[] { nameof(StartTime) });
        }
    }
}
