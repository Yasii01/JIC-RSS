
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JicRss.Models.Concerns;

namespace JicRss.Models;

[Table("enrollments")]
public class Enrollment : ErdTable
{
    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("enroll_id")] public int EnrollId { get; set; }
    [Column("enroll_semester")] public string EnrollSemester { get; set; } = "";
    [Column("enroll_status")] public string EnrollStatus { get; set; } = "Registered";
    
    [Column("enroll_registered_date", TypeName = "datetime2(0)")] public DateTime EnrollRegisteredDate { get; set; }
    
    [Column("enroll_updated_date", TypeName = "datetime2(0)")] public DateTime? EnrollUpdatedDate { get; set; }
    [Column("student_id")] public int StudentId { get; set; }
    [Column("section_id")] public int SectionId { get; set; }
    
    [Column("coord_id")] public int? CoordId { get; set; }

    
    
    public Student? Student { get; set; }

    
    public Section? Section { get; set; }

    
    public SchedulingCoordinator? Coordinator { get; set; }
}
