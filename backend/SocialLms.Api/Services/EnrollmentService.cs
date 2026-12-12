using Microsoft.EntityFrameworkCore;
using SocialLms.Api.Data;
using SocialLms.Api.Models;

namespace SocialLms.Api.Services;

public class EnrollmentService(LmsDbContext db)
{
    /// <summary>Enroll a user exactly once; concurrent duplicates collapse to one row.</summary>
    public async Task<bool> Enroll(string userId, int courseId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("Authentication required");
        if (!await db.Courses.AnyAsync(c => c.Id == courseId))
            throw new KeyNotFoundException("Course not found");
        db.Enrollments.Add(new Enrollment { CourseId = courseId, UserId = userId });
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    public Task<List<Course>> EnrolledCourses(string userId) =>
        db.Enrollments.Where(e => e.UserId == userId).Select(e => e.Course).ToListAsync();

    public Task<int> EnrollmentCount(int courseId) =>
        db.Enrollments.CountAsync(e => e.CourseId == courseId);
}
