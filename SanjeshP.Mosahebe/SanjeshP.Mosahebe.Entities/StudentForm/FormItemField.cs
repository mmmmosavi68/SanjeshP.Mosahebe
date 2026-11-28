using SanjeshP.Mosahebe.Entities.Common;
using SanjeshP.Mosahebe.Entities.Exam;
using System.ComponentModel.DataAnnotations.Schema;

namespace SanjeshP.Mosahebe.Entities.StudentForm
{
    public class FormItemField : BaseEntity<int>
    {
        public int FormItemID { get; set; }

        [ForeignKey(nameof(FormItemID))]
        public FormItem FormItems { get; set; }

        public int ExamFieldID { get; set; }

        [ForeignKey(nameof(ExamFieldID))]
        public ExamField ExamFields { get; set; }
    }
}