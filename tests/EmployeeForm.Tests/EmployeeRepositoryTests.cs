using EmployeeForm.Data;
using EmployeeForm.Models;
using EmployeeForm.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EmployeeForm.Tests;

public class EmployeeRepositoryTests
{
    private static AppDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("db_" + Guid.NewGuid())
            .Options;
        return new AppDbContext(options);
    }

    private static async Task<AppDbContext> SeededContext()
    {
        var ctx = NewContext();
        ctx.Employees.AddRange(
            new Employee { EmployeeCode = "EMP0001", FirstName = "Aarav", MiddleName = "Kumar", LastName = "Sharma", Gender = "Male",   ContactNo = "9812345678", Email = "a@x.com", DateOfBirth = new DateTime(1995, 8, 20), EntryDate = new DateTime(2026, 7, 10) },
            new Employee { EmployeeCode = "EMP0002", FirstName = "Priya", MiddleName = "Rani",  LastName = "Verma",  Gender = "Female", ContactNo = "9822001122", Email = "p@x.com", DateOfBirth = new DateTime(1993, 3, 12), EntryDate = new DateTime(2026, 7, 20) },
            new Employee { EmployeeCode = "EMP0003", FirstName = "Sneha", LastName = "Iyer",   Gender = "Female", ContactNo = "9833445566", Email = "s@x.com", DateOfBirth = new DateTime(1998, 11, 5), EntryDate = new DateTime(2026, 7, 25) }
        );
        await ctx.SaveChangesAsync();
        return ctx;
    }

    [Fact]
    public async Task ContactExists_ReturnsTrue_ForExistingContact()
    {
        using var ctx = await SeededContext();
        var repo = new EmployeeRepository(ctx);

        Assert.True(await repo.ContactExistsAsync("9812345678", excludeId: 0));
        Assert.False(await repo.ContactExistsAsync("0000000000", excludeId: 0));
    }

    [Fact]
    public async Task ContactExists_ExcludesSelf()
    {
        using var ctx = await SeededContext();
        var repo = new EmployeeRepository(ctx);
        var self = ctx.Employees.First(e => e.ContactNo == "9812345678").Id;

        Assert.False(await repo.ContactExistsAsync("9812345678", excludeId: self));
    }

    [Fact]
    public async Task DuplicatePerson_MatchesOnNameAndDob()
    {
        using var ctx = await SeededContext();
        var repo = new EmployeeRepository(ctx);

        Assert.True(await repo.DuplicatePersonExistsAsync("Aarav", "Kumar", "Sharma", new DateTime(1995, 8, 20), 0));
        Assert.False(await repo.DuplicatePersonExistsAsync("Aarav", "Kumar", "Sharma", new DateTime(2000, 1, 1), 0));
    }

    [Fact]
    public async Task GetMaxCodeSequence_ReturnsHighestSuffix()
    {
        using var ctx = await SeededContext();
        var repo = new EmployeeRepository(ctx);

        Assert.Equal(3, await repo.GetMaxCodeSequenceAsync());
    }

    [Fact]
    public async Task GetMaxCodeSequence_EmptyTable_ReturnsZero()
    {
        using var ctx = NewContext();
        var repo = new EmployeeRepository(ctx);

        Assert.Equal(0, await repo.GetMaxCodeSequenceAsync());
    }

    [Fact]
    public async Task Search_ByGender_FiltersCorrectly()
    {
        using var ctx = await SeededContext();
        var repo = new EmployeeRepository(ctx);

        var females = await repo.SearchAsync(null, null, null, "Female");

        Assert.Equal(2, females.Count);
        Assert.All(females, e => Assert.Equal("Female", e.Gender));
    }

    [Fact]
    public async Task Search_ByEntryDateRange_IsInclusive()
    {
        using var ctx = await SeededContext();
        var repo = new EmployeeRepository(ctx);

        var result = await repo.SearchAsync(
            new DateTime(2026, 7, 20), new DateTime(2026, 7, 25), null, null);

        Assert.Equal(2, result.Count); // Priya (20th) + Sneha (25th), Aarav (10th) excluded
        Assert.DoesNotContain(result, e => e.FirstName == "Aarav");
    }

    [Fact]
    public async Task Search_ByName_MatchesPartial()
    {
        using var ctx = await SeededContext();
        var repo = new EmployeeRepository(ctx);

        var result = await repo.SearchAsync(null, null, "Sharma", null);

        Assert.Single(result);
        Assert.Equal("Aarav", result[0].FirstName);
    }

    [Fact]
    public async Task SuggestNames_ReturnsMatches_ForPartialTerm()
    {
        using var ctx = await SeededContext();
        var repo = new EmployeeRepository(ctx);

        var suggestions = await repo.SuggestNamesAsync("iy", take: 10);

        Assert.Contains("Sneha Iyer", suggestions);
        Assert.Contains("Priya Rani Verma", suggestions); // "iy" also appears in Priya
    }

    [Fact]
    public async Task SuggestNames_EmptyTerm_ReturnsEmpty()
    {
        using var ctx = await SeededContext();
        var repo = new EmployeeRepository(ctx);

        Assert.Empty(await repo.SuggestNamesAsync("", take: 10));
    }

    [Fact]
    public async Task Delete_RemovesEmployee()
    {
        using var ctx = await SeededContext();
        var repo = new EmployeeRepository(ctx);
        var id = ctx.Employees.First().Id;

        await repo.DeleteAsync(id);

        Assert.Null(await repo.GetByIdAsync(id));
        Assert.Equal(2, (await repo.GetAllAsync()).Count);
    }
}
