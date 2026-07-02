using CourseService.Models;

namespace CourseService.Repository
{
    public interface IStudentAssessmentRepository
    {
        Task<StudentAssessmentSubmission> AddResult(StudentAssessmentSubmission result);
        Task<List<StudentAssessmentSubmission>> GetTutorResults(string tutorId);
        Task<List<StudentAssessmentSubmission>> GetAssessmentResult(int assessmentId);
    }
}
