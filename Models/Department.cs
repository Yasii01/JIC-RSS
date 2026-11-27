
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JicRss.Models.Concerns;

namespace JicRss.Models;

[Table("departments")]
public class Department : ErdTable
{
    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("dept_id")] public int DeptId { get; set; }
    [Column("dept_code")] public string DeptCode { get; set; } = "";
    [Column("dept_name")] public string DeptName { get; set; } = "";
    [Column("dept_email")] public string DeptEmail { get; set; } = "";
    [Column("dept_phone")] public string DeptPhone { get; set; } = "";
    [Column("admin_id")] public int AdminId { get; set; }

    
    
    public Administrator? Administrator { get; set; }

    
    public ICollection<Student> Students { get; set; } = new List<Student>();

    
    public ICollection<AcademicAdvisor> Advisors { get; set; } = new List<AcademicAdvisor>();

    
    public HeadOfDepartment? Head { get; set; }

    
    public ICollection<SchedulingCoordinator> Coordinators { get; set; } = new List<SchedulingCoordinator>();

    
    public ICollection<Course> Courses { get; set; } = new List<Course>();

    
    [NotMapped] public int StudentsCount { get; set; }
    [NotMapped] public int CoursesCount { get; set; }
    [NotMapped] public int AdvisorsCount { get; set; }
    [NotMapped] public int CoordinatorsCount { get; set; }
}
