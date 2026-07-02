namespace CourseService.Models
{
    public class Assessment
    {
        public int AssessmentId { get; set; }
        public string Topic { get; set; }
        public DateTime CreatedAt { get; set; }
        public Guid TutorId { get; set; }

        public List<AssessmentMcq> Mcqs { get; set; }
        public List<AssessmentCoding> CodingQuestions { get; set; }

    }
}
