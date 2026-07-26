using System.ComponentModel.DataAnnotations;

namespace EmployeeForm.Models;

/// <summary>
/// A single education row belonging to an employee
/// (Degree, Passing Year, Percentage). Added client-side into a
/// temporary grid, then persisted together with the employee.
/// </summary>
public class Education
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    [MaxLength(100)]
    public string Degree { get; set; } = string.Empty;

    public int PassingYear { get; set; }

    public decimal Percentage { get; set; }

    public Employee? Employee { get; set; }
}
