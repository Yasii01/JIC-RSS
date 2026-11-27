
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JicRss.Models.Concerns;

namespace JicRss.Models;

[Table("courses")]
public class Course : ErdTable
{
    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("course_id")] public int CourseId { get; set; }
    [Column("course_code")] public string CourseCode { get; set; } = "";
    [Column("course_name")] public string CourseName { get; set; } = "";
    
    [Column("course_credit_hours")] public byte CourseCreditHours { get; set; }
    
    [Column("course_level")] public byte CourseLevel { get; set; }
    
    [Column("course_is_active")] public bool CourseIsActive { get; set; } = true;
    [Column("dept_id")] public int DeptId { get; set; }

    
    
    public Department? Department { get; set; }

    
    public ICollection<Section> Sections { get; set; } = new List<Section>();

    
    
    public ICollection<Course> Prerequisites { get; set; } = new List<Course>();

    
    public ICollection<Course> RequiredBy { get; set; } = new List<Course>();

    
    [NotMapped] public string Label => CourseCode + " — " + CourseName;

    
    [NotMapped] public int SectionsCount { get; set; }
}
