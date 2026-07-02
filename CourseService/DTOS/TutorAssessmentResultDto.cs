namespace CourseService.DTOS
{
    public class TutorAssessmentResultDto
    {
        public Guid StudentId { get; set; }

        public int AssessmentId { get; set; }

        public int TotalScore { get; set; }

        public int McqScore { get; set; }

        public int CodingScore { get; set; }

        public string Analysis { get; set; }

        public DateTime SubmittedAt { get; set; }
    }
}
