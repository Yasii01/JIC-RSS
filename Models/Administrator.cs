
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace JicRss.Models;

[Table("administrators")]
public class Administrator : Account
{
    public const string ROLE = "admin";
    public const string PREFIX = "admin";
    public const string HISTORY_ROLE = "Administrator";

    [NotMapped] public override string Role => ROLE;
    [NotMapped] public override string Prefix => PREFIX;
    [NotMapped] public override string HistoryRole => HISTORY_ROLE;

    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("admin_id")] public int AdminId { get; set; }
    [Column("admin_staff_id")] public string AdminStaffId { get; set; } = "";
    [Column("admin_fname")] public string AdminFname { get; set; } = "";
    [Column("admin_lname")] public string AdminLname { get; set; } = "";
    [Column("admin_email")] public string AdminEmail { get; set; } = "";
    [JsonIgnore, Column("admin_password")] public string AdminPassword { get; set; } = "";   
    [Column("admin_phone")] public string AdminPhone { get; set; } = "";
    
    [Column("admin_is_active")] public bool AdminIsActive { get; set; } = true;

    
    [NotMapped] public override string Fname { get => AdminFname; set => AdminFname = value; }
    [NotMapped] public override string Lname { get => AdminLname; set => AdminLname = value; }
    [NotMapped] public override string EmailValue { get => AdminEmail; set => AdminEmail = value; }
    [NotMapped] public override string PasswordHash { get => AdminPassword; set => AdminPassword = value; }
    [NotMapped] public override string Phone { get => AdminPhone; set => AdminPhone = value; }
    [NotMapped] public override bool IsActiveValue { get => AdminIsActive; set => AdminIsActive = value; }
    [NotMapped] public override string StaffId { get => AdminStaffId; set => AdminStaffId = value; }
    [NotMapped] public override int Key => AdminId;

    
    
    public ICollection<Department> Departments { get; set; } = new List<Department>();
}
