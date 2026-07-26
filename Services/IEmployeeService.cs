using EmployeeForm.Models;
using EmployeeForm.ViewModels;

namespace EmployeeForm.Services;

public interface IEmployeeService
{
    Task<List<Employee>> GetAllAsync();
    Task<Employee?> GetByIdAsync(int id);

    /// <summary>Creates an employee, generating the code and saving the photo.</summary>
    Task<OperationResult> CreateAsync(EmployeeViewModel model);

    /// <summary>Updates an existing employee.</summary>
    Task<OperationResult> UpdateAsync(EmployeeViewModel model);

    Task DeleteAsync(int id);

    Task<List<Employee>> SearchAsync(ReportFilterViewModel filter);
    Task<List<string>> SuggestNamesAsync(string term);
}
