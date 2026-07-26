namespace EmployeeForm.Services;

/// <summary>Simple success/failure envelope carrying business-rule messages.</summary>
public class OperationResult
{
    public bool Success { get; init; }
    public List<string> Errors { get; init; } = new();

    public static OperationResult Ok() => new() { Success = true };

    public static OperationResult Fail(params string[] errors) =>
        new() { Success = false, Errors = errors.ToList() };
}
