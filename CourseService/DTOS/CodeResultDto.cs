namespace CourseService.DTOS
{
    public class CodeResultDto
    {
        public int Marks { get; set; }

        public bool IsCorrect { get; set; }

        public List<string> Errors { get; set; } = new();

        public string Feedback { get; set; } = string.Empty;

        public string Output { get; set; }
        public string ExpectedOutput { get; set; }



    }
}
