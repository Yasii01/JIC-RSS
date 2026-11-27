
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using JicRss.Data;
using JicRss.Support.Rules;
using JicRss.Support.Validation;
using Microsoft.AspNetCore.Mvc;

namespace JicRss.ViewModels;


public class RegisterRequest : FormRequest, IValidatableObject
{
    

    
    public override void Prepare()
    {
        FirstName = (FirstName ?? "").Trim();
        LastName = (LastName ?? "").Trim();
        UniversityId = (UniversityId ?? "").Trim();
        Phone = RssPhone.Clean(Phone);
        Email = (Email ?? "").Trim().ToLowerInvariant();
    }

    
    [FromForm(Name = "first_name")] [Display(Name = "First name")]
    [Required(ErrorMessage = "First name is required")] [MaxLength(50, ErrorMessage = "First name must be at most 50 characters")]
    public string? FirstName { get; set; }

    
    [FromForm(Name = "last_name")] [Display(Name = "Last name")]
    [Required(ErrorMessage = "Last name is required")] [MaxLength(50, ErrorMessage = "Last name must be at most 50 characters")]
    public string? LastName { get; set; }

    
    [FromForm(Name = "university_id")] [Display(Name = "University ID")]
    [Required(ErrorMessage = "University ID is required")] [Digits(9, ErrorMessage = "The ID must be exactly 9 digits")]
    public string? UniversityId { get; set; }

    
    [FromForm(Name = "phone")] [Display(Name = "Mobile number")]
    [Required(ErrorMessage = "Mobile number is required")] [RssPhone]
    public string? Phone { get; set; }

    
    [FromForm(Name = "email")] [Display(Name = "University email")]
    [Required(ErrorMessage = "University email is required")]
    [EmailAddress(ErrorMessage = "Use your college address ending in @jic.edu.sa")]
    [EndsWith("@jic.edu.sa", ErrorMessage = "Use your college address ending in @jic.edu.sa")]
    public string? Email { get; set; }

    
    [FromForm(Name = "dept_id")] [Display(Name = "Department")]
    [Required(ErrorMessage = "Choose your department")]
    public int? DeptId { get; set; }

    
    [FromForm(Name = "academic_level")] [Display(Name = "Academic level")]
    [Required(ErrorMessage = "Choose your level")] [Range(1, 10, ErrorMessage = "Choose your level")]
    public int? AcademicLevel { get; set; }

    
    [FromForm(Name = "password")] [Display(Name = "Password")]
    [Required(ErrorMessage = "Password is required")] [StrongPassword]
    public string? Password { get; set; }

    
    [FromForm(Name = "password_confirmation")] [Display(Name = "Confirm password")]
    [Required(ErrorMessage = "Confirm password is required")] [Compare("Password", ErrorMessage = "The two passwords do not match")]
    public string? PasswordConfirmation { get; set; }

    
    [FromForm(Name = "terms")] [Display(Name = "Terms of use")]
    [Accepted(ErrorMessage = "Confirm your details and accept the terms of use")]
    public string? Terms { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        var db = DbRules.Db(ctx);

        
        if (!string.IsNullOrEmpty(UniversityId) && DbRules.Sync(DbRules.IsUniqueAsync<Models.Student>(db, "StudentUniversityId", UniversityId)) == false)
            yield return new ValidationResult("This university ID already has an account", new[] { "university_id" });
        
        if (!string.IsNullOrEmpty(Phone) && DbRules.Sync(DbRules.IsUniqueAsync<Models.Student>(db, "StudentPhone", Phone)) == false)
            yield return new ValidationResult("This mobile number is already registered", new[] { "phone" });
        
        if (!string.IsNullOrEmpty(Email) && DbRules.Sync(DbRules.IsUniqueAsync<Models.Student>(db, "StudentEmail", Email)) == false)
            yield return new ValidationResult("This university email already has an account", new[] { "email" });
        
        if (Regex.IsMatch(UniversityId ?? "", @"^\d{9}$") && Email != UniversityId + "@jic.edu.sa")
            yield return new ValidationResult("Use your college address: your university ID followed by @jic.edu.sa", new[] { "email" });
        
        if (DeptId.HasValue && DbRules.Sync(DbRules.ExistsAsync<Models.Department>(db, "DeptId", DeptId.Value)) == false)
            yield return new ValidationResult("Choose your department", new[] { "dept_id" });
    }

    public override Dictionary<string, object?> Validated() => new()
    {
        ["first_name"] = FirstName, ["last_name"] = LastName, ["university_id"] = UniversityId, ["phone"] = Phone,
        ["email"] = Email, ["dept_id"] = DeptId, ["academic_level"] = AcademicLevel, ["password"] = Password,
        ["password_confirmation"] = PasswordConfirmation, ["terms"] = Terms,
    };
}
