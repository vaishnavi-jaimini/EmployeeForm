using EmployeeForm.Models;
using EmployeeForm.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using System.Text;

namespace EmployeeForm.Tests;

/// <summary>In-memory fake of the repository so the service can be unit-tested in isolation.</summary>
public class FakeEmployeeRepository : IEmployeeRepository
{
    public readonly List<Employee> Store = new();
    private int _nextId = 1;

    public Task<List<Employee>> GetAllAsync() =>
        Task.FromResult(Store.OrderBy(e => e.Id).ToList());

    public Task<Employee?> GetByIdAsync(int id) =>
        Task.FromResult(Store.FirstOrDefault(e => e.Id == id));

    public Task AddAsync(Employee employee)
    {
        employee.Id = _nextId++;
        Store.Add(employee);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Employee employee)
    {
        var idx = Store.FindIndex(e => e.Id == employee.Id);
        if (idx >= 0) Store[idx] = employee;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(int id)
    {
        Store.RemoveAll(e => e.Id == id);
        return Task.CompletedTask;
    }

    public Task<bool> ContactExistsAsync(string contactNo, int excludeId) =>
        Task.FromResult(Store.Any(e => e.ContactNo == contactNo && e.Id != excludeId));

    public Task<bool> DuplicatePersonExistsAsync(
        string firstName, string? middleName, string lastName, DateTime dob, int excludeId) =>
        Task.FromResult(Store.Any(e =>
            e.Id != excludeId &&
            e.FirstName == firstName &&
            e.LastName == lastName &&
            (e.MiddleName ?? "") == (middleName ?? "") &&
            e.DateOfBirth == dob));

    public Task<int> GetMaxCodeSequenceAsync()
    {
        var max = 0;
        foreach (var e in Store)
            if (e.EmployeeCode.Length > 3 && int.TryParse(e.EmployeeCode[3..], out var n) && n > max)
                max = n;
        return Task.FromResult(max);
    }

    public Task<List<Employee>> SearchAsync(DateTime? fromDate, DateTime? toDate, string? name, string? gender) =>
        Task.FromResult(Store.ToList());

    public Task<List<string>> SuggestNamesAsync(string term, int take) =>
        Task.FromResult(new List<string>());
}

/// <summary>Minimal IWebHostEnvironment that only needs to expose a writable WebRootPath.</summary>
public class FakeWebHostEnvironment : IWebHostEnvironment
{
    public string WebRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "empform_tests_" + Guid.NewGuid().ToString("N"));
    public IFileProvider WebRootFileProvider { get; set; } = null!;
    public string ApplicationName { get; set; } = "Tests";
    public IFileProvider ContentRootFileProvider { get; set; } = null!;
    public string ContentRootPath { get; set; } = Path.GetTempPath();
    public string EnvironmentName { get; set; } = "Test";
}

public static class FormFileFactory
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF };

    /// <summary>
    /// Builds an IFormFile. By default the bytes carry a valid PNG/JPEG signature
    /// matching the extension, so it passes the service's magic-byte check.
    /// Pass validSignature:false to simulate a spoofed file (right extension, wrong bytes).
    /// </summary>
    public static IFormFile Create(string fileName, string contentType,
        long sizeBytes = 1024, bool validSignature = true)
    {
        var body = Encoding.UTF8.GetBytes(new string('x', (int)sizeBytes));
        byte[] bytes = body;

        if (validSignature)
        {
            var sig = fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? Png
                    : (contentType.Contains("png") ? Png : Jpeg);
            bytes = sig.Concat(body).ToArray();
        }

        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "Photo", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }
}
