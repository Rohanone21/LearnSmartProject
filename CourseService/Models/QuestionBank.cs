using System.ComponentModel.DataAnnotations.Schema;

namespace CourseService.Models
{
    public class QuestionBank
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int QuestionBankId { get; set; }

        public string Question { get; set; }
        public string Answer { get; set; }
    }
}
