using System.Collections.Generic;

namespace SanjeshP.Mosahebe.Web.Areas.StudentForm.ViewModels
{
    /// <summary>
    /// اطلاعات سوابق ایستگاه‌های داوطلب
    /// </summary>
    public class StudentStationHistoryViewModel
    {
        public int StudentId { get; set; }

        public string StudentFullName { get; set; }

        public List<StudentStationHistoryItemViewModel> Stations { get; set; }
            = new List<StudentStationHistoryItemViewModel>();
    }

    /// <summary>
    /// اطلاعات هر ایستگاه و اساتید ثبت‌کننده نمره
    /// </summary>
    public class StudentStationHistoryItemViewModel
    {
        public int StationId { get; set; }

        public string StationName { get; set; }

        public List<string> TeacherNames { get; set; }
            = new List<string>();
    }
}