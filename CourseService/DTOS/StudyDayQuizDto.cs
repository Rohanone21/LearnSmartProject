namespace CourseService.DTOS
{
    public class StudyDayQuizDto
    {
         public string Question {  get; set; }

        public List<string> Options { get; set; }

        public string CorrectAnswer { get; set; }

    }
}
