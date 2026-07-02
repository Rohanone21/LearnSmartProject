using CourseService.Models;
using System;

namespace CourseService.Repository
{
    public interface ICourseRepository
    {
        Task<Course> CreateAsync(Course course);
        Task<List<Course>> GetAllAsync();
        Task<Course> GetByIdAsync(int id);
        Task<Course> UpdateAsync(Course course);
        Task<bool> DeleteAsync(int id);





    }
}
