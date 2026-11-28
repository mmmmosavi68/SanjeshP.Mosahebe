namespace SanjeshP.Mosahebe.Presentation.ViewModels
{
    public class FormItemFieldViewModel
    {
        public int Id { get; set; }             // Id جدول FormItemField
        public int FormItemId { get; set; }     // شناسه آیتم فرم
        public int ExamFieldId { get; set; }    // شناسه رشته آزمون
        public string ExamFieldTitle { get; set; } // عنوان رشته (برای نمایش)
        public int? StandardCode { get; set; }  // کد استاندارد
    }
}