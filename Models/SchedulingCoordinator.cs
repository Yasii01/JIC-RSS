
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace JicRss.Models;

[Table("scheduling_coordinators")]
public class SchedulingCoordinator : Account
{
    public const string ROLE = "coordinator";
    public const string PREFIX = "coord";
    public const string HISTORY_ROLE = "Scheduling Coordinator";

    [NotMapped] public override string Role => ROLE;
    [NotMapped] public override string Prefix => PREFIX;
    [NotMapped] public override string HistoryRole => HISTORY_ROLE;

    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("coord_id")] public int CoordId { get; set; }
    [Column("coord_staff_id")] public string CoordStaffId { get; set; } = "";
    [Column("coord_fname")] public string CoordFname { get; set; } = "";
    [Column("coord_lname")] public string CoordLname { get; set; } = "";
    [Column("coord_email")] public string CoordEmail { get; set; } = "";
    [JsonIgnore, Column("coord_password")] public string CoordPassword { get; set; } = "";   
    [Column("coord_phone")] public string CoordPhone { get; set; } = "";
    
    [Column("coord_is_active")] public bool CoordIsActive { get; set; } = true;
    [Column("dept_id")] public int DeptId { get; set; }

    
    [NotMapped] public override string Fname { get => CoordFname; set => CoordFname = value; }
    [NotMapped] public override string Lname { get => CoordLname; set => CoordLname = value; }
    [NotMapped] public override string EmailValue { get => CoordEmail; set => CoordEmail = value; }
    [NotMapped] public override string PasswordHash { get => CoordPassword; set => CoordPassword = value; }
    [NotMapped] public override string Phone { get => CoordPhone; set => CoordPhone = value; }
    [NotMapped] public override bool IsActiveValue { get => CoordIsActive; set => CoordIsActive = value; }
    [NotMapped] public override string StaffId { get => CoordStaffId; set => CoordStaffId = value; }
    [NotMapped] public override int Key => CoordId;
    [NotMapped] public override int? DeptIdValue { get => DeptId; set { if (value.HasValue) DeptId = value.Value; } }

    
    
    public Department? Department { get; set; }
}
