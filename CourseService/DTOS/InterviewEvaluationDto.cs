namespace CourseService.DTOS
{
    public class InterviewEvaluationDto
    {
        public int Score { get; set; }

        public string Feedback { get; set; }

        public List<string> Strengths { get; set; }

        public List<string> Weaknesses { get; set; }

        public string SuggestedAnswer { get; set; }


    }
}
