namespace CourseService.DTOS
{
    public class StudyDayNotesDto
    {
        public int DayNumber { get; set; }
        public string Title { get; set; } = string.Empty;

        public string Notes { get; set; } = string.Empty;
    }
}
