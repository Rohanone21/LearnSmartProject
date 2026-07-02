namespace CourseService.Models
{
    public class AssessmentCoding
    {
        public int Id { get; set; }

        public int AssessmentId { get; set; }

        public string Title { get; set; }

        public string ProblemStatement { get; set; }

        public string InputFormat { get; set; }

        public string OutputFormat { get; set; }

        public string Constraints { get; set; }
        public string Solution { get; set; }
        public List<string> SampleInputs { get; set; }
        public List<string> SampleOutputs { get; set; }


    }
}
