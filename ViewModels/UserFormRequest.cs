
using System.ComponentModel.DataAnnotations;
using JicRss.Data;
using JicRss.Models;
using JicRss.Support;
using JicRss.Support.Rules;
using JicRss.Support.Validation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JicRss.ViewModels;


public class UserFormRequest : FormRequest, IValidatableObject
{
    
    [FromForm(Name = "role")] public string Role { get; set; } = "student";

    
    [BindNever] public Account? User { get; set; }

    
    public override void Prepare()
    {
        Phone = RssPhone.Clean(Phone);
        Email = (Email ?? "").Trim().ToLowerInvariant();
    }

    
    [FromForm(Name = "staff_id")] [Display(Name = "Staff ID")]
    [Required(ErrorMessage = "Staff ID is required")]
    public string? StaffId { get; set; }

    
    [FromForm(Name = "first_name")] [Display(Name = "First name")]
    [Required(ErrorMessage = "First name is required")] [MaxLength(50)]
    public string? FirstName { get; set; }

    
    [FromForm(Name = "last_name")] [Display(Name = "Last name")]
    [Required(ErrorMessage = "Last name is required")] [MaxLength(50)]
    public string? LastName { get; set; }

    
    [FromForm(Name = "email")] [Display(Name = "University email")]
    [Required(ErrorMessage = "University email is required")]
    [EmailAddress(ErrorMessage = "Use a college address ending in @jic.edu.sa")]
    [EndsWith("@jic.edu.sa", ErrorMessage = "Use a college address ending in @jic.edu.sa")] [MaxLength(120)]
    public string? Email { get; set; }

    
    [FromForm(Name = "phone")] [Display(Name = "Mobile number")]
    [Required(ErrorMessage = "Mobile number is required")] [RssPhone]
    public string? Phone { get; set; }

    
    [FromForm(Name = "is_active")] public bool IsActive { get; set; }

    
    [FromForm(Name = "password")] [Display(Name = "Password")] [StrongPassword]
    public string? Password { get; set; }

    
    [FromForm(Name = "password_confirmation")] [Display(Name = "Confirm password")]
    public string? PasswordConfirmation { get; set; }

    
    [FromForm(Name = "dept_id")] [Display(Name = "Department")]
    public int? DeptId { get; set; }

    
    [FromForm(Name = "academic_level")] [Display(Name = "Academic level")]
    public int? AcademicLevel { get; set; }

    
    [FromForm(Name = "gpa")] [Display(Name = "GPA")] [Range(0, 4)]
    public decimal? Gpa { get; set; }

    
    [FromForm(Name = "completed_hours")] [Display(Name = "Completed hours")] [Range(0, 200)]
    public int? CompletedHours { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        var db = DbRules.Db(ctx);
        var isUpdate = User != null;
        var key = User?.Key;
        var student = Role == "student";
        var errors = new List<ValidationResult>();
        void Err(string field, string message) => errors.Add(new ValidationResult(message, new[] { field }));

        
        if (student)
        {
            if (!string.IsNullOrEmpty(StaffId) && !System.Text.RegularExpressions.Regex.IsMatch(StaffId, @"^\d{9}$")) Err("staff_id", "The ID must be exactly 9 digits");
        }
        else if (!string.IsNullOrEmpty(StaffId) && StaffId.Length > 12) Err("staff_id", "Staff ID must be at most 12 characters");

        
        bool Taken(Func<AppDbContext, bool> q) => q(db);
        if (!string.IsNullOrEmpty(StaffId))
        {
            var taken = Role switch
            {
                "student" => db.Students.Any(x => x.StudentUniversityId == StaffId && x.StudentId != key),
                "advisor" => db.AcademicAdvisors.Any(x => x.AdvisorStaffId == StaffId && x.AdvisorId != key),
                "hod" => db.HeadsOfDepartment.Any(x => x.HodStaffId == StaffId && x.HodId != key),
                "coordinator" => db.SchedulingCoordinators.Any(x => x.CoordStaffId == StaffId && x.CoordId != key),
                _ => db.Administrators.Any(x => x.AdminStaffId == StaffId && x.AdminId != key),
            };
            if (taken) Err("staff_id", "This ID already has an account");
        }
        if (!string.IsNullOrEmpty(Email))
        {
            var taken = Role switch
            {
                "student" => db.Students.Any(x => x.StudentEmail == Email && x.StudentId != key),
                "advisor" => db.AcademicAdvisors.Any(x => x.AdvisorEmail == Email && x.AdvisorId != key),
                "hod" => db.HeadsOfDepartment.Any(x => x.HodEmail == Email && x.HodId != key),
                "coordinator" => db.SchedulingCoordinators.Any(x => x.CoordEmail == Email && x.CoordId != key),
                _ => db.Administrators.Any(x => x.AdminEmail == Email && x.AdminId != key),
            };
            if (taken) Err("email", "This email already has an account");
        }
        if (student && !string.IsNullOrEmpty(Phone) && db.Students.Any(x => x.StudentPhone == Phone && x.StudentId != key))
            Err("phone", "This mobile number is already registered");

        
        if (!isUpdate && string.IsNullOrEmpty(Password)) Err("password", "Password is required");
        if (!string.IsNullOrEmpty(Password) || !isUpdate)
        {
            if (string.IsNullOrEmpty(PasswordConfirmation)) Err("password_confirmation", "Confirm password is required");
            else if (PasswordConfirmation != Password) Err("password_confirmation", "The two passwords do not match");
        }

        
        if (Role != "admin")
        {
            if (!DeptId.HasValue) Err("dept_id", "Department is required");
            else if (!db.Departments.Any(d => d.DeptId == DeptId)) Err("dept_id", "Department is invalid");
            
            else if (Role == "hod" && db.HeadsOfDepartment.Any(h => h.DeptId == DeptId && h.HodId != key))
                Err("dept_id", "This department already has a head of department");
        }
        if (student && !AcademicLevel.HasValue) Err("academic_level", "Academic level is required");
        if (student && AcademicLevel is < 1 or > 10) Err("academic_level", "Academic level must be between 1 and 10");
        return errors;
    }

    public override Dictionary<string, object?> Validated() => new()
    {
        ["staff_id"] = StaffId, ["first_name"] = FirstName, ["last_name"] = LastName, ["email"] = Email, ["phone"] = Phone,
        ["is_active"] = IsActive, ["password"] = Password, ["password_confirmation"] = PasswordConfirmation, ["dept_id"] = DeptId,
        ["academic_level"] = AcademicLevel, ["gpa"] = Gpa, ["completed_hours"] = CompletedHours,
    };
}
