
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace JicRss.Models;

[Table("students")]
public class Student : Account
{
    public const string ROLE = "student";
    public const string PREFIX = "student";
    public const string HISTORY_ROLE = "Student";

    [NotMapped] public override string Role => ROLE;
    [NotMapped] public override string Prefix => PREFIX;
    [NotMapped] public override string HistoryRole => HISTORY_ROLE;

    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("student_id")] public int StudentId { get; set; }
    [Column("student_university_id", TypeName = "char(9)")] public string StudentUniversityId { get; set; } = "";
    [Column("student_fname")] public string StudentFname { get; set; } = "";
    [Column("student_lname")] public string StudentLname { get; set; } = "";
    [Column("student_email")] public string StudentEmail { get; set; } = "";
    [JsonIgnore, Column("student_password")] public string StudentPassword { get; set; } = "";   
    [Column("student_phone")] public string StudentPhone { get; set; } = "";
    
    [Column("student_academic_level")] public byte StudentAcademicLevel { get; set; }
    
    [Column("student_is_active")] public bool StudentIsActive { get; set; } = true;
    [Column("dept_id")] public int DeptId { get; set; }
    
    [Column("student_gpa", TypeName = "decimal(3,2)")] public decimal? StudentGpa { get; set; }
    
    [Column("student_completed_hours")] public short? StudentCompletedHours { get; set; }

    
    [NotMapped] public override string Fname { get => StudentFname; set => StudentFname = value; }
    [NotMapped] public override string Lname { get => StudentLname; set => StudentLname = value; }
    [NotMapped] public override string EmailValue { get => StudentEmail; set => StudentEmail = value; }
    [NotMapped] public override string PasswordHash { get => StudentPassword; set => StudentPassword = value; }
    [NotMapped] public override string Phone { get => StudentPhone; set => StudentPhone = value; }
    [NotMapped] public override bool IsActiveValue { get => StudentIsActive; set => StudentIsActive = value; }
    [NotMapped] public override string StaffId { get => StudentUniversityId; set => StudentUniversityId = value; }
    [NotMapped] public override int Key => StudentId;
    [NotMapped] public override int? DeptIdValue { get => DeptId; set { if (value.HasValue) DeptId = value.Value; } }

    
    
    public Department? Department { get; set; }

    
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();

    
    public ICollection<NormalRequest> NormalRequests { get; set; } = new List<NormalRequest>();

    
    public ICollection<SpecialRequest> SpecialRequests { get; set; } = new List<SpecialRequest>();

    
    public ICollection<QueueTicket> QueueTickets { get; set; } = new List<QueueTicket>();
}
