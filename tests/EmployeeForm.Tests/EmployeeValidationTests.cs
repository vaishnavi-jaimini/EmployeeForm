using System.ComponentModel.DataAnnotations;
using EmployeeForm.ViewModels;
using Xunit;

namespace EmployeeForm.Tests;

public class EmployeeValidationTests
{
    // Runs DataAnnotations attributes AND IValidatableObject.Validate.
    private static List<string> Validate(EmployeeViewModel m)
    {
        var ctx = new ValidationContext(m);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(m, ctx, results, validateAllProperties: true);
        return results.Select(r => r.ErrorMessage ?? "").ToList();
    }

    private static EmployeeViewModel Valid() => new()
    {
        FirstName = "John",
        LastName = "Doe",
        DateOfBirth = new DateTime(1990, 1, 1),
        Gender = "Male",
        ContactNo = "9876543210",
        Email = "john@example.com"
    };

    [Fact]
    public void ValidModel_HasNoErrors()
    {
        Assert.Empty(Validate(Valid()));
    }

    [Theory]
    [InlineData("John3")]
    [InlineData("John@")]
    [InlineData("John Doe")]
    [InlineData("123")]
    public void FirstName_WithDigitsOrSymbols_IsInvalid(string name)
    {
        var m = Valid();
        m.FirstName = name;
        Assert.Contains(Validate(m), e => e.Contains("letters only"));
    }

    [Fact]
    public void FirstName_Empty_IsRequired()
    {
        var m = Valid();
        m.FirstName = "";
        Assert.Contains(Validate(m), e => e.Contains("First name is required"));
    }

    [Theory]
    [InlineData("123")]        // too short
    [InlineData("12345678901")] // too long
    [InlineData("98765abcd0")] // letters
    [InlineData("987 654 32")] // spaces
    public void ContactNo_NotTenDigits_IsInvalid(string contact)
    {
        var m = Valid();
        m.ContactNo = contact;
        Assert.Contains(Validate(m), e => e.Contains("10 digits"));
    }

    [Theory]
    [InlineData("plainaddress")]
    [InlineData("no-at-sign.com")]
    [InlineData("missingdot@example")]
    public void Email_Invalid_IsRejected(string email)
    {
        var m = Valid();
        m.Email = email;
        Assert.Contains(Validate(m), e => e.Contains("valid email"));
    }

    [Fact]
    public void Dob_FutureDate_IsInvalid()
    {
        var m = Valid();
        m.DateOfBirth = DateTime.Today.AddDays(1);
        Assert.Contains(Validate(m), e => e.Contains("future date"));
    }

    [Fact]
    public void Dob_UnderEighteen_IsInvalid()
    {
        var m = Valid();
        m.DateOfBirth = DateTime.Today.AddYears(-17); // 17 years old
        Assert.Contains(Validate(m), e => e.Contains("at least 18"));
    }

    [Fact]
    public void Dob_ExactlyEighteenToday_IsValid()
    {
        var m = Valid();
        m.DateOfBirth = DateTime.Today.AddYears(-18);
        Assert.DoesNotContain(Validate(m), e => e.Contains("at least 18"));
    }

    [Theory]
    [InlineData("Other")]
    [InlineData("")]
    [InlineData("male")] // case-sensitive
    public void Gender_NotMaleOrFemale_IsInvalid(string gender)
    {
        var m = Valid();
        m.Gender = gender;
        Assert.Contains(Validate(m), e =>
            e.Contains("Gender must be Male or Female") || e.Contains("Gender is required"));
    }

    [Fact]
    public void MiddleName_Optional_WhenEmpty_IsValid()
    {
        var m = Valid();
        m.MiddleName = "";
        Assert.Empty(Validate(m));
    }
}
