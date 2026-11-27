
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace JicRss.Models;

[Table("academic_advisors")]
public class AcademicAdvisor : Account
{
    public const string ROLE = "advisor";
    public const string PREFIX = "advisor";
    public const string HISTORY_ROLE = "Academic Advisor";

    [NotMapped] public override string Role => ROLE;
    [NotMapped] public override string Prefix => PREFIX;
    [NotMapped] public override string HistoryRole => HISTORY_ROLE;

    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("advisor_id")] public int AdvisorId { get; set; }
    [Column("advisor_staff_id")] public string AdvisorStaffId { get; set; } = "";
    [Column("advisor_fname")] public string AdvisorFname { get; set; } = "";
    [Column("advisor_lname")] public string AdvisorLname { get; set; } = "";
    [Column("advisor_email")] public string AdvisorEmail { get; set; } = "";
    [JsonIgnore, Column("advisor_password")] public string AdvisorPassword { get; set; } = "";   
    [Column("advisor_phone")] public string AdvisorPhone { get; set; } = "";
    
    [Column("advisor_is_active")] public bool AdvisorIsActive { get; set; } = true;
    [Column("dept_id")] public int DeptId { get; set; }

    
    [NotMapped] public override string Fname { get => AdvisorFname; set => AdvisorFname = value; }
    [NotMapped] public override string Lname { get => AdvisorLname; set => AdvisorLname = value; }
    [NotMapped] public override string EmailValue { get => AdvisorEmail; set => AdvisorEmail = value; }
    [NotMapped] public override string PasswordHash { get => AdvisorPassword; set => AdvisorPassword = value; }
    [NotMapped] public override string Phone { get => AdvisorPhone; set => AdvisorPhone = value; }
    [NotMapped] public override bool IsActiveValue { get => AdvisorIsActive; set => AdvisorIsActive = value; }
    [NotMapped] public override string StaffId { get => AdvisorStaffId; set => AdvisorStaffId = value; }
    [NotMapped] public override int Key => AdvisorId;
    [NotMapped] public override int? DeptIdValue { get => DeptId; set { if (value.HasValue) DeptId = value.Value; } }

    
    
    public Department? Department { get; set; }

    
    public ICollection<SpecialRequest> SpecialRequests { get; set; } = new List<SpecialRequest>();

    
    public IEnumerable<SpecialRequest> Waiting() => SpecialRequests.Where(r => r.SreqStatus == "With Advisor");
}
