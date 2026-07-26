namespace EmployeeForm.ViewModels;

/// <summary>Filter criteria for the Employee report screen.</summary>
public class ReportFilterViewModel
{
    /// <summary>Entry-date range start (inclusive).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>Entry-date range end (inclusive).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Free-text name search (the "Google-like" web service field).</summary>
    public string? Name { get; set; }

    /// <summary>"", "Male" or "Female".</summary>
    public string? Gender { get; set; }
}
