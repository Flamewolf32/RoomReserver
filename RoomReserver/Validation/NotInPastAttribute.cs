using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace RoomReserver.Validation;

[AttributeUsage(AttributeTargets.Property)]
public class NotInPastAttribute : ValidationAttribute, IClientModelValidator
{
    public NotInPastAttribute() : base("The {0} can't be in the past.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is DateTime date && date.Date < DateTime.Today)
        {
            var members = validationContext.MemberName is null ? null : new[] { validationContext.MemberName };
            return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), members);
        }

        return ValidationResult.Success;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        Merge(context.Attributes, "data-val", "true");
        Merge(context.Attributes, "data-val-notinpast", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }

    private static void Merge(IDictionary<string, string> attributes, string key, string value)
    {
        if (!attributes.ContainsKey(key))
        {
            attributes.Add(key, value);
        }
    }
}
