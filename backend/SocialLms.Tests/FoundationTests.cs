using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SocialLms.Api.Data;
using SocialLms.Api.Services;

namespace SocialLms.Tests;

public sealed class LmsFixture : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public LmsFixture()
    {
        _connection.Open();
        using var db = CreateDb();
        db.Database.EnsureCreated();
    }

    public LmsDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<LmsDbContext>().UseSqlite(_connection).Options;
        return new LmsDbContext(options);
    }

    public void Dispose() => _connection.Dispose();
}

public class CatalogTests(LmsFixture fixture) : IClassFixture<LmsFixture>
{
    [Fact]
    public async Task CreateCourse_ThenLessonsAreOrdered()
    {
        await using var db = fixture.CreateDb();
        var catalog = new CatalogService(db);
        var course = await catalog.CreateCourse("dotnet-basics", "Dotnet Basics", "First steps");
        await catalog.AddLesson(course.Id, "Intro");
        var second = await catalog.AddLesson(course.Id, "Setup");
        Assert.Equal(2, second.Position);
        Assert.Equal(2, (await catalog.ListCourses()).Single(c => c.Slug == "dotnet-basics").Lessons.Count);
    }

    [Fact]
    public async Task DuplicateSlugRejected()
    {
        await using var db = fixture.CreateDb();
        var catalog = new CatalogService(db);
        await catalog.CreateCourse("dup-course", "One", "");
        await Assert.ThrowsAsync<InvalidOperationException>(() => catalog.CreateCourse("dup-course", "Two", ""));
    }

    [Fact]
    public async Task InvalidInputRejected()
    {
        await using var db = fixture.CreateDb();
        var catalog = new CatalogService(db);
        await Assert.ThrowsAsync<ArgumentException>(() => catalog.CreateCourse("", "x", ""));
        await Assert.ThrowsAsync<ArgumentException>(() => catalog.CreateCourse("ok-slug", "", ""));
    }
}

public class EnrollmentTests(LmsFixture fixture) : IClassFixture<LmsFixture>
{
    private async Task<int> SeedCourse(string slug)
    {
        await using var db = fixture.CreateDb();
        return (await new CatalogService(db).CreateCourse(slug, slug, "")).Id;
    }

    [Fact]
    public async Task EnrollExactlyOnceUnderConcurrency()
    {
        var courseId = await SeedCourse("race-course");
        var barrier = new Barrier(2);
        var results = new bool[2];
        var tasks = Enumerable.Range(0, 2).Select(i => Task.Run(async () =>
        {
            await using var db = fixture.CreateDb();
            barrier.SignalAndWait(TimeSpan.FromSeconds(5));
            results[i] = await new EnrollmentService(db).Enroll("student-1", courseId);
        })).ToArray();
        await Task.WhenAll(tasks);
        Assert.Equal(new[] { false, true }, results.OrderBy(x => x));
        await using var check = fixture.CreateDb();
        Assert.Equal(1, await new EnrollmentService(check).EnrollmentCount(courseId));
    }

    [Fact]
    public async Task EnrolledCoursesAreOwnerOnly()
    {
        var courseId = await SeedCourse("owned-course");
        await using var db = fixture.CreateDb();
        var service = new EnrollmentService(db);
        await service.Enroll("student-a", courseId);
        Assert.Single(await service.EnrolledCourses("student-a"));
        Assert.Empty(await service.EnrolledCourses("student-b"));
    }

    [Fact]
    public async Task AnonymousAndMissingCourseRejected()
    {
        var courseId = await SeedCourse("guard-course");
        await using var db = fixture.CreateDb();
        var service = new EnrollmentService(db);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.Enroll("", courseId));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.Enroll("student-x", courseId + 999));
    }
}
