using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SocialLms.Api.Data;
using SocialLms.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LmsDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Lms") ?? "Data Source=lms.db"));
builder.Services.AddAuthorization();
builder.Services.AddIdentityApiEndpoints<IdentityUser>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<LmsDbContext>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<EnrollmentService>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<LmsDbContext>().Database.EnsureCreated();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapIdentityApi<IdentityUser>();

app.MapGet("/api/courses", async (CatalogService catalog) =>
    Results.Ok((await catalog.ListCourses()).Select(c => new
    {
        c.Id,
        c.Slug,
        c.Title,
        c.Summary,
        lessons = c.Lessons.Count
    })));

app.MapPost("/api/courses/{courseId:int}/enroll", async (int courseId, HttpContext http, EnrollmentService enrollments) =>
{
    var userId = http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    try
    {
        var first = await enrollments.Enroll(userId ?? "", courseId);
        return Results.Ok(new { enrolled = first });
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound(new { detail = "course not found" });
    }
}).RequireAuthorization();

app.MapGet("/api/my/courses", async (HttpContext http, EnrollmentService enrollments) =>
{
    var userId = http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;
    return Results.Ok((await enrollments.EnrolledCourses(userId)).Select(c => new { c.Id, c.Slug, c.Title }));
}).RequireAuthorization();

app.Run();

public partial class Program;
