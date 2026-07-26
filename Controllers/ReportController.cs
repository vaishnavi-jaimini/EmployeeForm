using EmployeeForm.Services;
using EmployeeForm.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeForm.Controllers;

public class ReportController : Controller
{
    private readonly IEmployeeService _service;

    public ReportController(IEmployeeService service) => _service = service;

    // Report screen with date-range, name and gender filters.
    public async Task<IActionResult> Index(ReportFilterViewModel filter)
    {
        var results = await _service.SearchAsync(filter);
        ViewBag.Filter = filter;
        return View(results);
    }
}
