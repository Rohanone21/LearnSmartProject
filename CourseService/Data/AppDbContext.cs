using CourseService.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseService.Data
{
    public class AppDbContext:DbContext
    {
        public AppDbContext(DbContextOptions options):base(options)
        {
            
        }
        public DbSet<Course> Coursesnew { get; set; }
        public DbSet<StudentAssessmentSubmission> StudentAssessmentSubmissions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Course>()
                .Property(c => c.Price)
                .HasPrecision(10, 2); // ✅ FIX DECIMAL ISSUE
        }
    }
}
