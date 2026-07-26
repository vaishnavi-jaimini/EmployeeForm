using EmployeeForm.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeForm.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Education> Educations => Set<Education>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Employee>(e =>
        {
            e.HasIndex(x => x.EmployeeCode).IsUnique();
            // Contact number is a natural unique key - blocks duplicate people.
            e.HasIndex(x => x.ContactNo).IsUnique();

            e.HasMany(x => x.Educations)
             .WithOne(x => x.Employee!)
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Education>(e =>
        {
            e.Property(x => x.Percentage).HasColumnType("decimal(5,2)");
        });
    }
}
