using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SocialLms.Api.Models;

namespace SocialLms.Api.Data;

public class LmsDbContext(DbContextOptions<LmsDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Course>().HasIndex(c => c.Slug).IsUnique();
        modelBuilder.Entity<Course>().Property(c => c.Slug).HasMaxLength(64);
        modelBuilder.Entity<Enrollment>().HasIndex(e => new { e.CourseId, e.UserId }).IsUnique();
        modelBuilder.Entity<Lesson>().HasIndex(l => new { l.CourseId, l.Position }).IsUnique();
    }
}
