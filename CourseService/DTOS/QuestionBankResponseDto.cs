namespace CourseService.DTOS
{
    public class QuestionBankResponseDto
    {
        public string Topic { get; set; }
        public List<TheoryQuestionDto> TheoryQuestions { get; set; }
        public List<CodingQuestionDto> CodingQuestions { get; set; }
    }
}
