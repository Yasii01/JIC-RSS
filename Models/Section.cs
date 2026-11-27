
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JicRss.Models.Concerns;

namespace JicRss.Models;

[Table("sections")]
public class Section : ErdTable
{
    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("section_id")] public int SectionId { get; set; }
    [Column("section_number")] public string SectionNumber { get; set; } = "";
    
    [Column("section_semester")] public string SectionSemester { get; set; } = "";
    
    [Column("section_days")] public string SectionDays { get; set; } = "";
    [Column("section_start_time", TypeName = "time(0)")] public TimeOnly SectionStartTime { get; set; }
    [Column("section_end_time", TypeName = "time(0)")] public TimeOnly SectionEndTime { get; set; }
    
    [Column("section_room")] public string SectionRoom { get; set; } = "";
    [Column("section_instructor")] public string SectionInstructor { get; set; } = "";
    
    [Column("section_capacity")] public short SectionCapacity { get; set; }
    
    [Column("section_enrolled")] public short SectionEnrolled { get; set; }
    [Column("section_status")] public string SectionStatus { get; set; } = "Open";
    [Column("course_id")] public int CourseId { get; set; }

    
    
    public Course? Course { get; set; }

    
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();

    
    [NotMapped] public int SeatsFree => Math.Max(0, SectionCapacity - SectionEnrolled);

    
    public bool IsFull() => SectionStatus == "Full" || SeatsFree == 0;

    
    [NotMapped] public string TimeRange => SectionStartTime.ToString("HH:mm") + "–" + SectionEndTime.ToString("HH:mm");

    
    [NotMapped]
    public string OptionLabel
    {
        get
        {
            var seats = SeatsFree;
            return SectionNumber + " — " + SectionDays + " " + TimeRange + " · " + SectionRoom + " · "
                + (seats == 0 ? "full" : seats + " " + (seats == 1 ? "seat" : "seats") + " free");
        }
    }
}
