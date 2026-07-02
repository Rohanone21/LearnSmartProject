namespace CourseService.DTOS
{
    public class SubmitAssessmentDto
    {
        public int AssessmentId { get; set; }

        public Guid StudentId { get; set; }
        public string Title { get; set; }
        public string TutorId { get; set; }
        public string Email { get; set; }


        public List<StudentMcqAnswerDto> Mcqs { get; set; }

        public List<StudentCodingDto> Coding { get; set; }
    }
}
