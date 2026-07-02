using CourseService.Data;
using CourseService.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseService.Repository
{
    public class StudentAssessmentRepository:IStudentAssessmentRepository
    {
        private readonly AppDbContext _context;

        public StudentAssessmentRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<StudentAssessmentSubmission> AddResult(StudentAssessmentSubmission result)
        {
            _context.StudentAssessmentSubmissions.Add(result);
            await _context.SaveChangesAsync();
            return result;

        }

      public async Task<List<StudentAssessmentSubmission>> GetTutorResults(string tutorId)
        {
            return await _context.StudentAssessmentSubmissions.Where(s=>s.TutorId==tutorId).
                OrderByDescending(s=>s.SubmittedAt).ToListAsync();
        }

        public async Task<List<StudentAssessmentSubmission>> GetAssessmentResult(int assessmentId)
        {
            return await _context.StudentAssessmentSubmissions
                .Where(s => s.AssessmentId == assessmentId).ToListAsync();
        }


    }
}
