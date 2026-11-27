
using System.ComponentModel.DataAnnotations;
using JicRss.Models;
using JicRss.Support;
using JicRss.Support.Rules;
using JicRss.Support.Validation;
using Microsoft.AspNetCore.Mvc;

namespace JicRss.ViewModels;


public class ProfileUpdateRequest : FormRequest, IValidatableObject
{
    
    [BindNever] public Account? User { get; set; }

    public override void Prepare() => Phone = RssPhone.Clean(Phone);

    
    
    [FromForm(Name = "phone")] [Display(Name = "Mobile number")]
    [Required(ErrorMessage = "Mobile number is required")] [RssPhone]
    public string? Phone { get; set; }

    
    
    [FromForm(Name = "current_password")] [Display(Name = "Current password")]
    public string? CurrentPassword { get; set; }

    
    [FromForm(Name = "password")] [Display(Name = "New password")]
    [StrongPassword]
    public string? Password { get; set; }

    
    
    [FromForm(Name = "password_confirmation")] [Display(Name = "Confirm password")]
    public string? PasswordConfirmation { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        
        if (User != null && !string.IsNullOrEmpty(Phone) && PhoneTaken(DbRules.Db(ctx)))
            yield return new ValidationResult("This mobile number is already registered", new[] { "phone" });

        if (!string.IsNullOrEmpty(Password))
        {
            
            if (string.IsNullOrEmpty(CurrentPassword))
                yield return new ValidationResult("Enter your current password to set a new one", new[] { "current_password" });
            
            else if (User != null && !Hash.Check(CurrentPassword, User.GetAuthPassword()))
                yield return new ValidationResult("Check your password and try again", new[] { "current_password" });
            if (string.IsNullOrEmpty(PasswordConfirmation))
                yield return new ValidationResult("Confirm password is required", new[] { "password_confirmation" });
            else if (PasswordConfirmation != Password)
                yield return new ValidationResult("The two passwords do not match", new[] { "password_confirmation" });
        }
    }

    private bool PhoneTaken(JicRss.Data.AppDbContext db)
    {
        var key = User!.Key;
        return User switch
        {
            Student => db.Students.Any(x => x.StudentPhone == Phone && x.StudentId != key),
            AcademicAdvisor => db.AcademicAdvisors.Any(x => x.AdvisorPhone == Phone && x.AdvisorId != key),
            HeadOfDepartment => db.HeadsOfDepartment.Any(x => x.HodPhone == Phone && x.HodId != key),
            SchedulingCoordinator => db.SchedulingCoordinators.Any(x => x.CoordPhone == Phone && x.CoordId != key),
            _ => db.Administrators.Any(x => x.AdminPhone == Phone && x.AdminId != key),
        };
    }

    public override Dictionary<string, object?> Validated() => new() { ["phone"] = Phone, ["current_password"] = CurrentPassword, ["password"] = Password, ["password_confirmation"] = PasswordConfirmation };
}
