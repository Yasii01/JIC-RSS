
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace JicRss.Models;

[Table("heads_of_department")]
public class HeadOfDepartment : Account
{
    public const string ROLE = "hod";
    public const string PREFIX = "hod";
    public const string HISTORY_ROLE = "Head of Department";

    [NotMapped] public override string Role => ROLE;
    [NotMapped] public override string Prefix => PREFIX;
    [NotMapped] public override string HistoryRole => HISTORY_ROLE;

    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("hod_id")] public int HodId { get; set; }
    [Column("hod_staff_id")] public string HodStaffId { get; set; } = "";
    [Column("hod_fname")] public string HodFname { get; set; } = "";
    [Column("hod_lname")] public string HodLname { get; set; } = "";
    [Column("hod_email")] public string HodEmail { get; set; } = "";
    [JsonIgnore, Column("hod_password")] public string HodPassword { get; set; } = "";   
    [Column("hod_phone")] public string HodPhone { get; set; } = "";
    
    [Column("hod_is_active")] public bool HodIsActive { get; set; } = true;
    [Column("dept_id")] public int DeptId { get; set; }

    
    [NotMapped] public override string Fname { get => HodFname; set => HodFname = value; }
    [NotMapped] public override string Lname { get => HodLname; set => HodLname = value; }
    [NotMapped] public override string EmailValue { get => HodEmail; set => HodEmail = value; }
    [NotMapped] public override string PasswordHash { get => HodPassword; set => HodPassword = value; }
    [NotMapped] public override string Phone { get => HodPhone; set => HodPhone = value; }
    [NotMapped] public override bool IsActiveValue { get => HodIsActive; set => HodIsActive = value; }
    [NotMapped] public override string StaffId { get => HodStaffId; set => HodStaffId = value; }
    [NotMapped] public override int Key => HodId;
    [NotMapped] public override int? DeptIdValue { get => DeptId; set { if (value.HasValue) DeptId = value.Value; } }

    
    
    public Department? Department { get; set; }
}
