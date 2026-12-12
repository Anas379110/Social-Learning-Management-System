using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SocialLms.Api.Data;
using SocialLms.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var pgHost = builder.Configuration["LMS_POSTGRES_HOST"];
builder.Services.AddDbContext<LmsDbContext>(options =>
{
    if (!string.IsNullOrEmpty(pgHost))
    {
        options.UseNpgsql($"Host={pgHost};Port={builder.Configuration["LMS_POSTGRES_PORT"] ?? "5432"};" +
                          $"Database={builder.Configuration["LMS_POSTGRES_NAME"]};" +
                          $"Username={builder.Configuration["LMS_POSTGRES_USER"]};" +
                          $"Password={builder.Configuration["LMS_POSTGRES_PASSWORD"]}");
    }
    else
    {
        options.UseSqlite(builder.Configuration.GetConnectionString("Lms") ?? "Data Source=lms.db");
    }
});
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
    var db = scope.ServiceProvider.GetRequiredService<LmsDbContext>();
    db.Database.EnsureCreated();
    if (!db.Courses.Any())
    {
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogService>();
        var aspnet = await catalog.CreateCourse("aspnet-core-foundations", "ASP.NET Core Foundations", "Build web APIs and apps on ASP.NET Core 8.");
        await catalog.AddLesson(aspnet.Id, "Minimal APIs");
        await catalog.AddLesson(aspnet.Id, "Dependency injection");
        await catalog.AddLesson(aspnet.Id, "Identity and cookies");
        var efcore = await catalog.CreateCourse("ef-core-data-access", "Data Access with EF Core", "Model, query and test data with EF Core.");
        await catalog.AddLesson(efcore.Id, "DbContext and entities");
        await catalog.AddLesson(efcore.Id, "Concurrency-safe writes");
        var signalr = await catalog.CreateCourse("signalr-realtime", "Real-time Apps with SignalR", "Push updates to browsers with SignalR hubs.");
        await catalog.AddLesson(signalr.Id, "Hubs and connections");
        await catalog.AddLesson(signalr.Id, "Groups and broadcast");
    }
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapIdentityApi<IdentityUser>();

app.MapPost("/logout", async (SignInManager<IdentityUser> signIn) =>
{
    await signIn.SignOutAsync();
    return Results.Ok();
}).RequireAuthorization();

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
