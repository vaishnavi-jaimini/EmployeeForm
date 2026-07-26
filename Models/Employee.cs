using System.ComponentModel.DataAnnotations;

namespace EmployeeForm.Models;

/// <summary>
/// Employee domain entity. Persisted to SQL Server via EF Core.
/// </summary>
public class Employee
{
    public int Id { get; set; }

    /// <summary>Auto-generated business key, e.g. EMP0001. Unique.</summary>
    [MaxLength(20)]
    public string EmployeeCode { get; set; } = string.Empty;

    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? MiddleName { get; set; }

    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;

    public DateTime DateOfBirth { get; set; }

    /// <summary>"Male" or "Female".</summary>
    [MaxLength(10)]
    public string Gender { get; set; } = string.Empty;

    [MaxLength(10)]
    public string ContactNo { get; set; } = string.Empty;

    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Relative web path of the stored photo, e.g. /uploads/abc.png.</summary>
    [MaxLength(260)]
    public string? PhotoPath { get; set; }

    /// <summary>Date the record was entered - drives the report date-range filter.</summary>
    public DateTime EntryDate { get; set; }

    public List<Education> Educations { get; set; } = new();

    /// <summary>Full display name used in the grid.</summary>
    public string FullName =>
        string.Join(" ", new[] { FirstName, MiddleName, LastName }
            .Where(p => !string.IsNullOrWhiteSpace(p)));

    /// <summary>Age in whole years, computed from DOB (never stored - always current).</summary>
    public int GetAge(DateTime asOf)
    {
        var age = asOf.Year - DateOfBirth.Year;
        if (DateOfBirth.Date > asOf.Date.AddYears(-age)) age--;
        return age;
    }
}
