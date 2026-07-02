namespace CourseService.DTOS
{
    public class CreateAssessmentDto
    {
        public string Topic { get; set; }

        public int McqCount { get; set; }

        public int CodingCount { get; set; }
    }
}
