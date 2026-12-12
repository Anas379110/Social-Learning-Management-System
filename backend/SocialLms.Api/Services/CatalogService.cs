using Microsoft.EntityFrameworkCore;
using SocialLms.Api.Data;
using SocialLms.Api.Models;

namespace SocialLms.Api.Services;

public class CatalogService(LmsDbContext db)
{
    public async Task<Course> CreateCourse(string slug, string title, string summary)
    {
        if (string.IsNullOrWhiteSpace(slug) || slug.Length > 64)
            throw new ArgumentException("Invalid slug", nameof(slug));
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title required", nameof(title));
        var course = new Course { Slug = slug.Trim(), Title = title.Trim(), Summary = summary.Trim() };
        db.Courses.Add(course);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new InvalidOperationException("Slug already exists");
        }
        return course;
    }

    public async Task<Lesson> AddLesson(int courseId, string title)
    {
        var course = await db.Courses.Include(c => c.Lessons).FirstOrDefaultAsync(c => c.Id == courseId)
            ?? throw new KeyNotFoundException("Course not found");
        var lesson = new Lesson { CourseId = courseId, Title = title.Trim(), Position = course.Lessons.Count + 1 };
        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();
        return lesson;
    }

    public Task<List<Course>> ListCourses() =>
        db.Courses.OrderBy(c => c.Slug).Include(c => c.Lessons).ToListAsync();
}
