namespace CourseService.DTOS
{
    public class CourseResponseDto
    {
        public int CourseId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public string Category { get; set; }
        public Guid CreatedBy { get; set; }
        public bool IsApproved { get; set; }
        public string Topic { get; set; }
        public string Keywords { get; set; }
        public string? Notes { get; set; }
    }
}
