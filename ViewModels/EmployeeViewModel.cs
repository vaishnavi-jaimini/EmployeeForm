using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace EmployeeForm.ViewModels;

/// <summary>
/// Carries the Employee form between browser and server and hosts the
/// server-side mirror of every client validation rule (defence in depth).
/// </summary>
public class EmployeeViewModel : IValidatableObject
{
    public int Id { get; set; }

    /// <summary>Read-only in the UI; assigned by the server on create.</summary>
    public string? EmployeeCode { get; set; }

    // Letters only (no digits, no special characters). Middle name optional.
    [Required(ErrorMessage = "First name is required")]
    [RegularExpression("^[A-Za-z]+$", ErrorMessage = "First name may contain letters only")]
    public string FirstName { get; set; } = string.Empty;

    [RegularExpression("^[A-Za-z]*$", ErrorMessage = "Middle name may contain letters only")]
    public string? MiddleName { get; set; }

    [Required(ErrorMessage = "Last name is required")]
    [RegularExpression("^[A-Za-z]+$", ErrorMessage = "Last name may contain letters only")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Date of birth is required")]
    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Gender is required")]
    public string Gender { get; set; } = string.Empty;

    [Required(ErrorMessage = "Contact number is required")]
    [RegularExpression(@"^\d{10}$", ErrorMessage = "Contact number must be exactly 10 digits")]
    public string ContactNo { get; set; } = string.Empty;

    // Must contain '@' and a dot in the domain (matches the client-side rule).
    [Required(ErrorMessage = "Email is required")]
    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        ErrorMessage = "Enter a valid email address (must contain @ and a dot)")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Newly uploaded photo (optional on edit).</summary>
    public IFormFile? Photo { get; set; }

    /// <summary>Existing photo path preserved across an edit post-back.</summary>
    public string? ExistingPhotoPath { get; set; }

    /// <summary>Education rows submitted from the temporary grid (JSON-bound).</summary>
    public List<EducationViewModel> Educations { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateOfBirth.HasValue)
        {
            var today = DateTime.Today;

            if (DateOfBirth.Value.Date > today)
                yield return new ValidationResult(
                    "Date of birth cannot be a future date", new[] { nameof(DateOfBirth) });

            var eighteenthBirthday = DateOfBirth.Value.Date.AddYears(18);
            if (eighteenthBirthday > today)
                yield return new ValidationResult(
                    "Employee must be at least 18 years old", new[] { nameof(DateOfBirth) });
        }

        if (Gender != "Male" && Gender != "Female")
            yield return new ValidationResult(
                "Gender must be Male or Female", new[] { nameof(Gender) });
    }
}
