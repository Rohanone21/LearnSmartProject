using CourseService.DTOS;

namespace CourseService.Service
{
    public interface IEmailService
    {

        Task SendAssessmentResultEmail(string toEmail,StudentAssessmentResult result);
        Task SendInterviewResultEmail(string toEmail, InterviewSessionResult result);

    }
}
