namespace CourseService.DTOS
{
    public class CodingProblemDto
    {

        public string Title { get; set; }
        public string ProblemStatement { get; set; }
        public string InputFormat { get; set; }

        public string OutputFormat { get; set; }

        public string Constraint { get; set; }

        public List<string> SampleInputs { get; set; }
        public List<string> SampleOutputs { get; set; }
    }
}
