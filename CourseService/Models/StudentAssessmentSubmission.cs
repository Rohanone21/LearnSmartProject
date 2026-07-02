namespace CourseService.Models
{
    public class StudentAssessmentSubmission
    {

        public int Id { get; set; }

        public int AssessmentId { get; set; }
        public string Title { get; set; }

        public Guid StudentId { get; set; }

        public string TutorId { get; set; }

        public int McqScore { get; set; }

        public int CodingScore { get; set; }

        public int TotalScore { get; set; }

        public string Analysis { get; set; }

        public string Strengths { get; set; }

        public string Weaknesses { get; set; }

        public string Recommendation { get; set; }

        public DateTime SubmittedAt { get; set; }
    }
}
