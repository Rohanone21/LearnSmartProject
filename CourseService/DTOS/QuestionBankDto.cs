using Newtonsoft.Json;

namespace CourseService.DTOS
{
    public class QuestionBankDto
    {
        public string Topic { get; set; }


        [JsonProperty("theoryQuestions")]
        public List<TheoryQuestionDto> TheoryQuestions { get; set; }
        [JsonProperty("codingQuestions")]
        public List<CodingQuestionDto> CodingQuestions { get; set; } 
    }
}
