using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CourseService.Models
{
    public class Course
    {
        
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CourseId { get; set; }

        [Required]
        public string Title { get; set; }

        [Required]
        public string Description { get; set; }

        [Required]
        public decimal Price { get; set; }

        [Required]
        public string Category { get; set; }

        [Required]
        public Guid CreatedBy { get; set;}
        
        public bool IsApproved { get; set;}=true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string Topic { get; set; }
        public string Keywords { get; set; }


        public string? Notes { get; set; }

       
    }
}
