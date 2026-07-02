namespace CourseService.DTOS
{
    public class StudentSubmitDto
    {
        public int AssessmentId { get; set; }

        public Guid StudentId { get; set; }

        public List<StudentMcqAnswerDto> Mcqs { get; set; }

        public List<StudentCodingAnswerDto> Coding { get; set; }
    }
}
