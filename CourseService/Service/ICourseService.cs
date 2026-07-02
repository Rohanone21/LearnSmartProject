using CourseService.DTOS;
using CourseService.Models;

namespace CourseService.Service
{
    public interface ICourseService
    {
        Task<CourseResponseDto> CreateCourse(CreateCourseDto courseDto,Guid tutorId);
        Task<List<CourseResponseDto>> GetAllCourses();
        Task<CourseResponseDto> GetCourseById(int id);
        Task<CourseResponseDto> UpdateCourse(int id,UpdateCourseDto dto,int tutorId);
        Task<List<QuizDto>> GenerateQuizFromNotes(string notes);
        Task<string> AskDoubtFromCourse(string notes, string question);
        Task<CodingProblemDto> GenerateCodingProblem(string topic);

    Task<CodeResultDto> EvaluateCode(string problem,string code,string language);

        Task<StudyPlanDto> GenerateStudyPlan(string topic, int days);


       Task<StudyDayNotesDto> GenerateDayNotes(string courseTopic,int dayNumber,string dayTitle);
        Task<bool> DeleteCourse(int id,int tutorId);
        Task<List<StudyDayQuizDto>> GenerateStudyDayQuiz(int dayNumber,string dayTitle,string notes);

        Task<List<InterviewQuestionDto>> GenerateInterviewQuestions(string companyName,
    string topic,
    int numberOfQuestions);

    Task<List<CompanyCodingQuestionDto>> GenerateCompanyCodingQuestions(string companyName,string topic,int numberOfQuestions);
     Task<StudyDayCodingDto> GenerateDayCodingQuestion(int dayNumber,string dayTitle);

        Task<Assessment> CreateAssessment(CreateAssessmentDto dto, Guid tutorId);
        Task<StudentAssessmentResult>SubmitAssessment(SubmitAssessmentDto dto);

        Task<List<TutorAssessmentResultDto>> GetTutorAssessmentResults(Guid tutorId);

        Task<QuestionBankDto> GenerateQuestionBank(string topic);

        Task SendEmail(string toEmail, string subject, string body);
        Task SendQuestionBankEmail(string email, QuestionBankDto bank);

        Task<List<InterviewQuestionsDto>> GenerateInterviewQuestion(string topic,string role,string company,int numberOfQuestions);
        Task<InterviewEvaluationDto>EvaluateInterviewAnswer(InterviewAnswerDto dto);
        Task<InterviewSessionResult> GenerateFinalInterviewResult(string role, int totalQuestions, List<InterviewEvaluationDto> results);
        Task<NotesSummaryDto> GenerateNotesSummary(string notes);
        Task<RevisionResponseDto> GenerateRevision(string notes);

    }
}
