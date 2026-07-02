namespace CourseService.DTOS
{
    public class RevisionResponseDto
    {
        public string QuickRevision { get; set; }

        public List<string> ImportantPoints { get; set; }

        public List<string> Keywords { get; set; }

        public List<CodingRevisionDto> CodingQuestions { get; set; }

        public List<InterviewRevisionDto> InterviewQuestions { get; set; }

        public string MindMap { get; set; }

        public string FlowChart { get; set; }

        public List<string> RevisionTips { get; set; }

        public List<string> CommonMistakes { get; set; }

        public List<ComplexityDto> ComplexityTable { get; set; }

        public List<string> Checklist { get; set; }
    }
}
