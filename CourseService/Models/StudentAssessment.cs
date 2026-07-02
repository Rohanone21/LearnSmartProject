namespace CourseService.Models
{
    public class StudentAssessment
    {
        public int Id { get; set; }

     

        public int AssessmentId { get; set; }

        public int McqMarks { get; set; }

        public int CodingMarks { get; set; }

        public int TotalMarks { get; set; }

        public string AIAnalysis { get; set; }

        public string Recommendation { get; set; }

        public DateTime SubmittedAt { get; set; }
    }
}
