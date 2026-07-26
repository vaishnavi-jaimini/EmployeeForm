using System.ComponentModel.DataAnnotations;

namespace EmployeeForm.ViewModels;

public class EducationViewModel
{
    [Required(ErrorMessage = "Degree is required")]
    public string Degree { get; set; } = string.Empty;

    [Range(1950, 2100, ErrorMessage = "Enter a valid passing year")]
    public int PassingYear { get; set; }

    [Range(0, 100, ErrorMessage = "Percentage must be between 0 and 100")]
    public decimal Percentage { get; set; }
}
