using EmployeeForm.Models;
using EmployeeForm.Repositories;
using EmployeeForm.ViewModels;

namespace EmployeeForm.Services;

/// <summary>
/// Application/business layer. Owns the rules that are not pure field
/// validation: employee-code generation, photo storage, duplicate checks
/// and mapping between ViewModels and entities.
/// </summary>
public class EmployeeService : IEmployeeService
{
    private static readonly string[] AllowedPhotoExtensions = { ".png", ".jpg", ".jpeg" };
    private static readonly string[] AllowedPhotoTypes = { "image/png", "image/jpeg", "image/jpg" };
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB

    private readonly IEmployeeRepository _repo;
    private readonly IWebHostEnvironment _env;

    public EmployeeService(IEmployeeRepository repo, IWebHostEnvironment env)
    {
        _repo = repo;
        _env = env;
    }

    public Task<List<Employee>> GetAllAsync() => _repo.GetAllAsync();

    public Task<Employee?> GetByIdAsync(int id) => _repo.GetByIdAsync(id);

    public async Task<OperationResult> CreateAsync(EmployeeViewModel model)
    {
        var duplicateCheck = await CheckDuplicatesAsync(model, excludeId: 0);
        if (!duplicateCheck.Success) return duplicateCheck;

        var photoError = await ValidatePhotoAsync(model.Photo);
        if (photoError is not null) return OperationResult.Fail(photoError);

        var employee = new Employee
        {
            EmployeeCode = await GenerateCodeAsync(),
            EntryDate = DateTime.Now
        };
        MapInto(employee, model);

        if (model.Photo is not null)
            employee.PhotoPath = await SavePhotoAsync(model.Photo);

        await _repo.AddAsync(employee);
        return OperationResult.Ok();
    }

    public async Task<OperationResult> UpdateAsync(EmployeeViewModel model)
    {
        var existing = await _repo.GetByIdAsync(model.Id);
        if (existing is null) return OperationResult.Fail("Employee not found");

        var duplicateCheck = await CheckDuplicatesAsync(model, excludeId: model.Id);
        if (!duplicateCheck.Success) return duplicateCheck;

        var photoError = await ValidatePhotoAsync(model.Photo);
        if (photoError is not null) return OperationResult.Fail(photoError);

        // Preserve immutable/system fields.
        var code = existing.EmployeeCode;
        var entryDate = existing.EntryDate;
        var currentPhoto = existing.PhotoPath;

        MapInto(existing, model);
        existing.EmployeeCode = code;
        existing.EntryDate = entryDate;
        existing.PhotoPath = model.Photo is not null
            ? await SavePhotoAsync(model.Photo)
            : currentPhoto;

        await _repo.UpdateAsync(existing);
        return OperationResult.Ok();
    }

    public Task DeleteAsync(int id) => _repo.DeleteAsync(id);

    public Task<List<Employee>> SearchAsync(ReportFilterViewModel f) =>
        _repo.SearchAsync(f.FromDate, f.ToDate, f.Name, f.Gender);

    public Task<List<string>> SuggestNamesAsync(string term) =>
        _repo.SuggestNamesAsync(term, take: 10);

    // ---- helpers -------------------------------------------------------

    private async Task<OperationResult> CheckDuplicatesAsync(EmployeeViewModel model, int excludeId)
    {
        var errors = new List<string>();

        if (await _repo.ContactExistsAsync(model.ContactNo, excludeId))
            errors.Add($"An employee with contact number {model.ContactNo} already exists.");

        if (model.DateOfBirth.HasValue && await _repo.DuplicatePersonExistsAsync(
                model.FirstName, model.MiddleName, model.LastName,
                model.DateOfBirth.Value.Date, excludeId))
            errors.Add("An employee with the same name and date of birth already exists.");

        return errors.Count == 0 ? OperationResult.Ok() : OperationResult.Fail(errors.ToArray());
    }

    private async Task<string> GenerateCodeAsync()
    {
        var next = await _repo.GetMaxCodeSequenceAsync() + 1;
        return $"EMP{next:D4}";
    }

    private static void MapInto(Employee entity, EmployeeViewModel model)
    {
        entity.FirstName = model.FirstName.Trim();
        entity.MiddleName = string.IsNullOrWhiteSpace(model.MiddleName) ? null : model.MiddleName.Trim();
        entity.LastName = model.LastName.Trim();
        entity.DateOfBirth = model.DateOfBirth!.Value.Date;
        entity.Gender = model.Gender;
        entity.ContactNo = model.ContactNo;
        entity.Email = model.Email.Trim();

        entity.Educations = model.Educations
            .Where(e => !string.IsNullOrWhiteSpace(e.Degree))
            .Select(e => new Education
            {
                Degree = e.Degree.Trim(),
                PassingYear = e.PassingYear,
                Percentage = e.Percentage
            })
            .ToList();
    }

    // PNG: 89 50 4E 47 0D 0A 1A 0A   JPEG: FF D8 FF
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly byte[] JpegSignature = { 0xFF, 0xD8, 0xFF };

    /// <summary>Returns an error message, or null when the photo is acceptable (or absent).</summary>
    private static async Task<string?> ValidatePhotoAsync(IFormFile? photo)
    {
        if (photo is null || photo.Length == 0) return null; // optional

        var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (!AllowedPhotoExtensions.Contains(ext) ||
            !AllowedPhotoTypes.Contains(photo.ContentType.ToLowerInvariant()))
            return "Photo must be a PNG or JPG image.";

        if (photo.Length > MaxPhotoBytes)
            return "Photo must be 2 MB or smaller.";

        // Verify the real file signature - extension/content-type alone are spoofable.
        var header = new byte[8];
        await using (var stream = photo.OpenReadStream())
        {
            var read = await stream.ReadAsync(header.AsMemory(0, 8));
            if (read < 3) return "Photo file is not a valid image.";
        }

        var isPng = header.Take(8).SequenceEqual(PngSignature);
        var isJpeg = header.Take(3).SequenceEqual(JpegSignature);
        if (!isPng && !isJpeg)
            return "Photo content is not a valid PNG or JPG image.";

        return null;
    }

    private async Task<string> SavePhotoAsync(IFormFile photo)
    {
        var uploadsRoot = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploadsRoot);

        var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var absolutePath = Path.Combine(uploadsRoot, fileName);

        await using var stream = new FileStream(absolutePath, FileMode.Create);
        await photo.CopyToAsync(stream);

        return $"/uploads/{fileName}";
    }
}
