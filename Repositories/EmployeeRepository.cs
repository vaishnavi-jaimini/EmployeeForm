using EmployeeForm.Data;
using EmployeeForm.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeForm.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly AppDbContext _db;

    public EmployeeRepository(AppDbContext db) => _db = db;

    public async Task<List<Employee>> GetAllAsync() =>
        await _db.Employees
            .AsNoTracking()
            .Include(e => e.Educations)
            .OrderBy(e => e.Id)
            .ToListAsync();

    public async Task<Employee?> GetByIdAsync(int id) =>
        await _db.Employees
            .Include(e => e.Educations)
            .FirstOrDefaultAsync(e => e.Id == id);

    public async Task AddAsync(Employee employee)
    {
        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(Employee employee)
    {
        // Replace the education collection wholesale (simple + correct for this form).
        var existingEducations = _db.Educations.Where(x => x.EmployeeId == employee.Id);
        _db.Educations.RemoveRange(existingEducations);

        _db.Employees.Update(employee);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.Employees.FindAsync(id);
        if (entity is not null)
        {
            _db.Employees.Remove(entity);
            await _db.SaveChangesAsync();
        }
    }

    public Task<bool> ContactExistsAsync(string contactNo, int excludeId) =>
        _db.Employees.AnyAsync(e => e.ContactNo == contactNo && e.Id != excludeId);

    public Task<bool> DuplicatePersonExistsAsync(
        string firstName, string? middleName, string lastName, DateTime dob, int excludeId) =>
        _db.Employees.AnyAsync(e =>
            e.Id != excludeId &&
            e.FirstName == firstName &&
            e.LastName == lastName &&
            (e.MiddleName ?? "") == (middleName ?? "") &&
            e.DateOfBirth == dob);

    public async Task<int> GetMaxCodeSequenceAsync()
    {
        // Codes look like EMP0007; strip the prefix and take the max number.
        var codes = await _db.Employees
            .Select(e => e.EmployeeCode)
            .ToListAsync();

        var max = 0;
        foreach (var code in codes)
        {
            if (code.Length > 3 && int.TryParse(code[3..], out var n) && n > max)
                max = n;
        }
        return max;
    }

    public async Task<List<Employee>> SearchAsync(
        DateTime? fromDate, DateTime? toDate, string? name, string? gender)
    {
        var query = _db.Employees.AsNoTracking().Include(e => e.Educations).AsQueryable();

        if (fromDate.HasValue)
            query = query.Where(e => e.EntryDate >= fromDate.Value.Date);

        if (toDate.HasValue)
        {
            var inclusiveEnd = toDate.Value.Date.AddDays(1);
            query = query.Where(e => e.EntryDate < inclusiveEnd);
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            var term = name.Trim().ToLower();
            query = query.Where(e =>
                (e.FirstName + " " + (e.MiddleName ?? "") + " " + e.LastName).ToLower().Contains(term)
                || e.FirstName.ToLower().Contains(term)
                || e.LastName.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(gender))
            query = query.Where(e => e.Gender == gender);

        return await query.OrderBy(e => e.Id).ToListAsync();
    }

    public async Task<List<string>> SuggestNamesAsync(string term, int take)
    {
        term = (term ?? string.Empty).Trim().ToLower();
        if (term.Length == 0) return new List<string>();

        var matches = await _db.Employees
            .Where(e => e.FirstName.ToLower().Contains(term) || e.LastName.ToLower().Contains(term))
            .OrderBy(e => e.FirstName)
            .Take(take)
            .Select(e => e.FirstName + " " + (e.MiddleName == null ? "" : e.MiddleName + " ") + e.LastName)
            .ToListAsync();

        return matches
            .Select(m => System.Text.RegularExpressions.Regex.Replace(m, @"\s+", " ").Trim())
            .Distinct()
            .ToList();
    }
}
