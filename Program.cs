using EmployeeForm.Data;
using EmployeeForm.Middleware;
using EmployeeForm.Repositories;
using EmployeeForm.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Serilog;

// Bootstrap logger - captures failures that happen before the host is built.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ---- Structured logging (console + rolling file) ----
    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File("logs/employeeform-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14));

    var connectionString = builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

    builder.Services.AddControllersWithViews();
    builder.Services.AddProblemDetails();

    builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

    builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
    builder.Services.AddScoped<IEmployeeService, EmployeeService>();

    // ---- Health checks (includes a DB connectivity probe) ----
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<AppDbContext>("database");

    // ---- Response compression ----
    builder.Services.AddResponseCompression(o =>
    {
        o.EnableForHttps = true;
        o.Providers.Add<BrotliCompressionProvider>();
        o.Providers.Add<GzipCompressionProvider>();
    });

    // ---- Upload / request size limits ----
    builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
    {
        o.MultipartBodyLengthLimit = 5 * 1024 * 1024; // 5 MB (photo capped at 2 MB in the service)
    });
    builder.WebHost.ConfigureKestrel(o =>
    {
        o.Limits.MaxRequestBodySize = 8 * 1024 * 1024;
        o.AddServerHeader = false; // don't leak "Server: Kestrel"
    });

    // ---- Behind a reverse proxy (nginx / IIS / cloud load balancer) ----
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.KnownNetworks.Clear();
        o.KnownProxies.Clear();
    });

    var app = builder.Build();

    app.UseForwardedHeaders();

    // ---- Database: apply migrations + seed on startup ----
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate();
        await DbSeeder.SeedAsync(db);
    }

    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}");
        app.UseHsts();
    }

    app.UseSecurityHeaders();
    app.UseHttpsRedirection();
    app.UseResponseCompression();

    // Long-lived caching for static assets (they are versioned via asp-append-version).
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = ctx =>
            ctx.Context.Response.Headers["Cache-Control"] = "public,max-age=604800"
    });

    app.UseSerilogRequestLogging();
    app.UseRouting();
    app.UseAuthorization();

    app.MapHealthChecks("/health");
    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Employee}/{action=Index}/{id?}");

    app.Run();
}
catch (Exception ex) when (ex is not Microsoft.Extensions.Hosting.HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

// Exposed so integration tests (WebApplicationFactory) can reference the entry point.
public partial class Program { }
