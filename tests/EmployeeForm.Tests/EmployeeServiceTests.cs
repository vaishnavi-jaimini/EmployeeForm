using EmployeeForm.Models;
using EmployeeForm.Services;
using EmployeeForm.ViewModels;
using Xunit;

namespace EmployeeForm.Tests;

public class EmployeeServiceTests
{
    private static EmployeeViewModel ValidModel() => new()
    {
        FirstName = "John",
        LastName = "Doe",
        DateOfBirth = new DateTime(1990, 5, 15),
        Gender = "Male",
        ContactNo = "9876543210",
        Email = "john.doe@example.com",
        Educations = new()
        {
            new EducationViewModel { Degree = "BSc", PassingYear = 2011, Percentage = 78.5m }
        }
    };

    private static (EmployeeService svc, FakeEmployeeRepository repo) BuildService()
    {
        var repo = new FakeEmployeeRepository();
        var env = new FakeWebHostEnvironment();
        return (new EmployeeService(repo, env), repo);
    }

    [Fact]
    public async Task Create_FirstEmployee_GeneratesCode_EMP0001()
    {
        var (svc, repo) = BuildService();

        var result = await svc.CreateAsync(ValidModel());

        Assert.True(result.Success);
        Assert.Single(repo.Store);
        Assert.Equal("EMP0001", repo.Store[0].EmployeeCode);
    }

    [Fact]
    public async Task Create_CodesIncrementSequentially()
    {
        var (svc, repo) = BuildService();

        await svc.CreateAsync(ValidModel());
        var second = ValidModel();
        second.ContactNo = "9000000002";
        second.FirstName = "Jane";
        await svc.CreateAsync(second);

        Assert.Equal(new[] { "EMP0001", "EMP0002" }, repo.Store.Select(e => e.EmployeeCode).ToArray());
    }

    [Fact]
    public async Task Create_SetsEntryDate_ToToday()
    {
        var (svc, repo) = BuildService();

        await svc.CreateAsync(ValidModel());

        Assert.Equal(DateTime.Today, repo.Store[0].EntryDate.Date);
    }

    [Fact]
    public async Task Create_PersistsEducationRows()
    {
        var (svc, repo) = BuildService();

        await svc.CreateAsync(ValidModel());

        var edu = Assert.Single(repo.Store[0].Educations);
        Assert.Equal("BSc", edu.Degree);
        Assert.Equal(2011, edu.PassingYear);
        Assert.Equal(78.5m, edu.Percentage);
    }

    [Fact]
    public async Task Create_DuplicateContact_Fails()
    {
        var (svc, repo) = BuildService();
        await svc.CreateAsync(ValidModel());

        var dup = ValidModel();
        dup.FirstName = "Different";
        dup.LastName = "Person";
        // same ContactNo as the first

        var result = await svc.CreateAsync(dup);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("contact number"));
        Assert.Single(repo.Store);
    }

    [Fact]
    public async Task Create_DuplicatePerson_SameNameAndDob_Fails()
    {
        var (svc, repo) = BuildService();
        await svc.CreateAsync(ValidModel());

        var dup = ValidModel();
        dup.ContactNo = "9111111111"; // different contact, same name + DOB

        var result = await svc.CreateAsync(dup);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("same name and date of birth"));
    }

    [Theory]
    [InlineData("photo.txt", "text/plain")]
    [InlineData("photo.gif", "image/gif")]
    [InlineData("photo.bmp", "image/bmp")]
    public async Task Create_NonPngJpgPhoto_Fails(string fileName, string contentType)
    {
        var (svc, _) = BuildService();
        var model = ValidModel();
        model.Photo = FormFileFactory.Create(fileName, contentType);

        var result = await svc.CreateAsync(model);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("PNG or JPG"));
    }

    [Fact]
    public async Task Create_OversizePhoto_Fails()
    {
        var (svc, _) = BuildService();
        var model = ValidModel();
        model.Photo = FormFileFactory.Create("big.png", "image/png", sizeBytes: 3 * 1024 * 1024);

        var result = await svc.CreateAsync(model);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("2 MB"));
    }

    [Fact]
    public async Task Create_SpoofedPhoto_PngExtensionButNotAnImage_Fails()
    {
        var (svc, _) = BuildService();
        var model = ValidModel();
        // .png name + image/png type, but the bytes are not a real PNG
        model.Photo = FormFileFactory.Create("fake.png", "image/png", validSignature: false);

        var result = await svc.CreateAsync(model);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("not a valid PNG or JPG"));
    }

    [Fact]
    public async Task Create_ValidPngPhoto_SavesFileAndSetsPath()
    {
        var (svc, repo) = BuildService();
        var model = ValidModel();
        model.Photo = FormFileFactory.Create("me.png", "image/png");

        var result = await svc.CreateAsync(model);

        Assert.True(result.Success);
        var path = repo.Store[0].PhotoPath;
        Assert.NotNull(path);
        Assert.StartsWith("/uploads/", path);
        Assert.EndsWith(".png", path);
    }

    [Fact]
    public async Task Update_PreservesCodeAndEntryDate()
    {
        var (svc, repo) = BuildService();
        await svc.CreateAsync(ValidModel());
        var original = repo.Store[0];
        var originalCode = original.EmployeeCode;
        var originalEntry = original.EntryDate;

        var edit = new EmployeeViewModel
        {
            Id = original.Id,
            FirstName = "Johnny",
            LastName = "Doe",
            DateOfBirth = new DateTime(1990, 5, 15),
            Gender = "Male",
            ContactNo = "9876500000",
            Email = "johnny@example.com"
        };

        var result = await svc.UpdateAsync(edit);

        Assert.True(result.Success);
        var updated = repo.Store.Single(e => e.Id == original.Id);
        Assert.Equal("Johnny", updated.FirstName);
        Assert.Equal(originalCode, updated.EmployeeCode);   // code unchanged
        Assert.Equal(originalEntry, updated.EntryDate);     // entry date unchanged
    }

    [Fact]
    public async Task Update_MissingEmployee_Fails()
    {
        var (svc, _) = BuildService();
        var edit = ValidModel();
        edit.Id = 999;

        var result = await svc.UpdateAsync(edit);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("not found"));
    }

    [Fact]
    public async Task Create_TrimsWhitespace_AndNullsEmptyMiddleName()
    {
        var (svc, repo) = BuildService();
        var model = ValidModel();
        model.FirstName = "  John  ";
        model.MiddleName = "   ";
        model.Email = "  john.doe@example.com ";

        await svc.CreateAsync(model);

        var e = repo.Store[0];
        Assert.Equal("John", e.FirstName);
        Assert.Null(e.MiddleName);
        Assert.Equal("john.doe@example.com", e.Email);
    }
}
