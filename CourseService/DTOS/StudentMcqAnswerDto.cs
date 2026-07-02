namespace CourseService.DTOS
{
    public class StudentMcqAnswerDto
    {
        public int QuestionId { get; set; }

        public string Answer { get; set; }

        public string CorrectAnswer { get; set; }
    }
}
