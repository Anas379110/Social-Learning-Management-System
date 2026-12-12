using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SocialLms.Api.Data;
using SocialLms.Api.Models;

namespace SocialLms.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.ConfigureServices(services =>
        {
            var descriptor = services.Single(d => d.ServiceType == typeof(DbContextOptions<LmsDbContext>));
            services.Remove(descriptor);
            services.AddDbContext<LmsDbContext>(options => options.UseSqlite(_connection));
        });
    }

    public int SeedCourse(string slug)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LmsDbContext>();
        var course = new Course { Slug = slug, Title = slug, Summary = "" };
        db.Courses.Add(course);
        db.SaveChanges();
        return course.Id;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
    }
}

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient ClientWithCookies() =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    private static async Task Login(HttpClient client, string email)
    {
        var register = await client.PostAsJsonAsync("/register", new { email, password = "Passw0rd123" });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        var login = await client.PostAsJsonAsync("/login?useCookies=true", new { email, password = "Passw0rd123" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task HealthAndPublicCatalog()
    {
        var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/courses")).StatusCode);
    }

    [Fact]
    public async Task LogoutClearsCookieSession()
    {
        var client = ClientWithCookies();
        await Login(client, $"logout-{Guid.NewGuid():N}@test.dev");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/my/courses")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/my/courses")).StatusCode);
    }

    [Fact]
    public async Task AnonymousCannotEnrollOrListOwn()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/courses/1/enroll", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/my/courses")).StatusCode);
    }

    [Fact]
    public async Task RegisterLoginEnrollExactlyOnce()
    {
        var courseId = factory.SeedCourse("http-flow-course");
        var client = ClientWithCookies();
        await Login(client, "flow-student@example.com");

        var first = await client.PostAsync($"/api/courses/{courseId}/enroll", null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Contains("true", await first.Content.ReadAsStringAsync());

        var second = await client.PostAsync($"/api/courses/{courseId}/enroll", null);
        Assert.Contains("false", await second.Content.ReadAsStringAsync());

        var mine = await client.GetStringAsync("/api/my/courses");
        Assert.Contains("http-flow-course", mine);
    }

    [Fact]
    public async Task EnrollMissingCourseIs404()
    {
        var client = ClientWithCookies();
        await Login(client, "missing-student@example.com");
        var response = await client.PostAsync("/api/courses/424242/enroll", null);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

public class PageTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task RootServesHtmlPage()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("text/html", response.Content.Headers.ContentType?.ToString());
        Assert.Contains("Social LMS", await response.Content.ReadAsStringAsync());
    }
}

public class SeedTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task SeededCoursesAppearInCatalog()
    {
        var client = factory.CreateClient();
        var body = await client.GetStringAsync("/api/courses");
        Assert.Contains("aspnet-core-foundations", body);
        Assert.Contains("signalr-realtime", body);
    }
}
