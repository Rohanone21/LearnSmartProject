using CourseService.Data;
using CourseService.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace CourseService.Repository
{
    public class CourseRepository:ICourseRepository
    {
        private readonly AppDbContext _context;

        public CourseRepository(AppDbContext context)
        {
            _context = context;
        }
        public async Task<Course> CreateAsync(Course course)
        {
            await _context.Coursesnew.AddAsync(course);
            await _context.SaveChangesAsync();
            return course;
        }
        public async Task<List<Course>> GetAllAsync()
        {
            return await _context.Coursesnew.ToListAsync();
        }
        public async Task<Course> GetByIdAsync(int id)
        {
            return await _context.Coursesnew.FirstOrDefaultAsync(k => k.CourseId== id);
        }

        public async Task<Course> UpdateAsync(Course course)
        {
             _context.Coursesnew.Update(course);
            await _context.SaveChangesAsync();
            return course;
        }
        public async Task<bool> DeleteAsync(int id)
        {
            var courses = await _context.Coursesnew.FindAsync(id);
            if (courses == null)
            {
                return false;
            }
             _context.Coursesnew.Remove(courses);
            await _context.SaveChangesAsync();
           return true;
        }



    }
}