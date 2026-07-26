using EmployeeForm.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeForm.Data;

/// <summary>Seeds a few demo employees into an empty database.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Employees.AnyAsync()) return;

        var entry = new DateTime(2026, 7, 20);
        db.Employees.AddRange(
            new Employee
            {
                EmployeeCode = "EMP0001", FirstName = "Aarav", MiddleName = "Kumar", LastName = "Sharma",
                Gender = "Male", ContactNo = "9812345678", Email = "aarav.sharma@example.com",
                DateOfBirth = new DateTime(1995, 8, 20), EntryDate = entry,
                Educations = new() { new Education { Degree = "B.Tech", PassingYear = 2017, Percentage = 81.4m } }
            },
            new Employee
            {
                EmployeeCode = "EMP0002", FirstName = "Priya", MiddleName = "Rani", LastName = "Verma",
                Gender = "Female", ContactNo = "9822001122", Email = "priya.verma@example.com",
                DateOfBirth = new DateTime(1993, 3, 12), EntryDate = entry,
                Educations = new() { new Education { Degree = "MBA", PassingYear = 2016, Percentage = 80.0m } }
            },
            new Employee
            {
                EmployeeCode = "EMP0003", FirstName = "Sneha", LastName = "Iyer",
                Gender = "Female", ContactNo = "9833445566", Email = "sneha.iyer@example.com",
                DateOfBirth = new DateTime(1998, 11, 5), EntryDate = entry,
                Educations = new() { new Education { Degree = "B.Sc", PassingYear = 2019, Percentage = 88.2m } }
            },
            new Employee
            {
                EmployeeCode = "EMP0004", FirstName = "Rohan", MiddleName = "Anil", LastName = "Mehta",
                Gender = "Male", ContactNo = "9844778899", Email = "rohan.mehta@example.com",
                DateOfBirth = new DateTime(1990, 6, 25), EntryDate = entry,
                Educations = new() { new Education { Degree = "BBA", PassingYear = 2011, Percentage = 68.9m } }
            }
        );
        await db.SaveChangesAsync();
    }
}
