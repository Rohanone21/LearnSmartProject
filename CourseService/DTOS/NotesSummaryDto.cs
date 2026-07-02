namespace CourseService.DTOS
{
    public class NotesSummaryDto
    {
        public string Summary { get; set; } = "";
        public List<string> ImportantPoints { get; set; } = new();
        public List<string> Keywords { get; set; } = new();


    }
}
