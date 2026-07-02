namespace CourseService.DTOS
{
    public class InterviewSessionResult
    {

        public string Role { get; set; }

        public int TotalQuestions { get; set; }

        public int AnsweredQuestions { get; set; }

        public int SkippedQuestions { get; set; }

        public int TotalScore { get; set; }

        public int MaximumScore { get; set; }

        public double Percentage { get; set; }

        public double AverageScore { get; set; }

        public List<string> KeyStrengths { get; set; }

        public List<string> KeyWeaknesses { get; set; }

        public string OverallFeedback { get; set; }

        public string Recommendation { get; set; }

        public string HiringVerdict { get; set; }
    }
}
