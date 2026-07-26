using EmployeeForm.Models;
using Xunit;

namespace EmployeeForm.Tests;

public class EmployeeAgeTests
{
    private static Employee WithDob(DateTime dob) => new() { DateOfBirth = dob };

    [Fact]
    public void Age_ExactBirthday_CountsFullYears()
    {
        var e = WithDob(new DateTime(2000, 6, 15));
        Assert.Equal(26, e.GetAge(new DateTime(2026, 6, 15)));
    }

    [Fact]
    public void Age_DayBeforeBirthday_IsOneLess()
    {
        var e = WithDob(new DateTime(2000, 6, 15));
        Assert.Equal(25, e.GetAge(new DateTime(2026, 6, 14)));
    }

    [Fact]
    public void Age_DayAfterBirthday_Increments()
    {
        var e = WithDob(new DateTime(2000, 6, 15));
        Assert.Equal(26, e.GetAge(new DateTime(2026, 6, 16)));
    }

    [Fact]
    public void Age_LeapDayBirthday_HandledOnNonLeapYear()
    {
        var e = WithDob(new DateTime(2000, 2, 29));
        // As of 28-Feb-2025 they have not yet "turned" for the year.
        Assert.Equal(24, e.GetAge(new DateTime(2025, 2, 28)));
        Assert.Equal(25, e.GetAge(new DateTime(2025, 3, 1)));
    }

    [Fact]
    public void FullName_JoinsPartsAndSkipsEmptyMiddle()
    {
        Assert.Equal("John Doe",
            new Employee { FirstName = "John", MiddleName = null, LastName = "Doe" }.FullName);
        Assert.Equal("John Kumar Doe",
            new Employee { FirstName = "John", MiddleName = "Kumar", LastName = "Doe" }.FullName);
    }
}
