namespace CourseService.DTOS
{
    public class FinalInterviewRequest
    {

        public string Email { get; set; }
        public string Role { get; set; }
        public

  int totalQuestions { get; set; }

        public List<InterviewEvaluationDto> Results { get; set; }
    }
}
