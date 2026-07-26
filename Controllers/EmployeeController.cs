using System.Text.Json;
using EmployeeForm.Services;
using EmployeeForm.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeForm.Controllers;

public class EmployeeController : Controller
{
    private static readonly JsonSerializerOptions JsonOpts =
        new(JsonSerializerDefaults.Web);

    private readonly IEmployeeService _service;

    public EmployeeController(IEmployeeService service) => _service = service;

    // Grid + form page.
    public async Task<IActionResult> Index()
    {
        var employees = await _service.GetAllAsync();
        return View(employees);
    }

    // Returns one employee (incl. educations) as JSON to populate the edit form.
    [HttpGet]
    public async Task<IActionResult> Get(int id)
    {
        var e = await _service.GetByIdAsync(id);
        if (e is null) return NotFound();

        return Json(new
        {
            id = e.Id,
            employeeCode = e.EmployeeCode,
            firstName = e.FirstName,
            middleName = e.MiddleName,
            lastName = e.LastName,
            dateOfBirth = e.DateOfBirth.ToString("yyyy-MM-dd"),
            gender = e.Gender,
            contactNo = e.ContactNo,
            email = e.Email,
            photoPath = e.PhotoPath,
            educations = e.Educations.Select(x => new
            {
                degree = x.Degree,
                passingYear = x.PassingYear,
                percentage = x.Percentage
            })
        });
    }

    // Single endpoint for create (Id == 0) and update.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(EmployeeViewModel model, string? educationsJson)
    {
        if (!string.IsNullOrWhiteSpace(educationsJson))
        {
            try
            {
                model.Educations =
                    JsonSerializer.Deserialize<List<EducationViewModel>>(educationsJson, JsonOpts)
                    ?? new();
            }
            catch (JsonException)
            {
                model.Educations = new();
            }
        }

        if (!ModelState.IsValid)
            return UnprocessableEntity(new { errors = CollectModelErrors() });

        var result = model.Id == 0
            ? await _service.CreateAsync(model)
            : await _service.UpdateAsync(model);

        if (!result.Success)
            return UnprocessableEntity(new { errors = result.Errors });

        return Ok(new { success = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        return Ok(new { success = true });
    }

    // Autocomplete "web service" - Google-style name suggestions.
    [HttpGet]
    public async Task<IActionResult> SuggestNames(string term)
    {
        var names = await _service.SuggestNamesAsync(term ?? string.Empty);
        return Json(names);
    }

    private List<string> CollectModelErrors() =>
        ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct()
            .ToList();
}
