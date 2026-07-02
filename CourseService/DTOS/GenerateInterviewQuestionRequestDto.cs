namespace CourseService.DTOS
{
    public class GenerateInterviewQuestionRequestDto
    {
        public string CompanyName { get; set; }
        public string Topic { get; set; }
        public int NumberOfQuestions { get; set; }

    }
}
