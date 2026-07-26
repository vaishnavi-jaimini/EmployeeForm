using EmployeeForm.Models;

namespace EmployeeForm.Repositories;

/// <summary>
/// Data-access abstraction for employees. Keeps EF Core out of the
/// controllers/services and makes the code unit-testable (Repository pattern).
/// </summary>
public interface IEmployeeRepository
{
    Task<List<Employee>> GetAllAsync();
    Task<Employee?> GetByIdAsync(int id);
    Task AddAsync(Employee employee);
    Task UpdateAsync(Employee employee);
    Task DeleteAsync(int id);

    /// <summary>True if another employee already uses this contact number.</summary>
    Task<bool> ContactExistsAsync(string contactNo, int excludeId);

    /// <summary>True if another employee has the same full name + DOB.</summary>
    Task<bool> DuplicatePersonExistsAsync(
        string firstName, string? middleName, string lastName, DateTime dob, int excludeId);

    /// <summary>Highest numeric suffix currently used by an EMP#### code.</summary>
    Task<int> GetMaxCodeSequenceAsync();

    /// <summary>Report query with optional date-range, name and gender filters.</summary>
    Task<List<Employee>> SearchAsync(
        DateTime? fromDate, DateTime? toDate, string? name, string? gender);

    /// <summary>Autocomplete source for the name "web service".</summary>
    Task<List<string>> SuggestNamesAsync(string term, int take);
}
