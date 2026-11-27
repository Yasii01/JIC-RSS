
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using JicRss.Support;
using JicRss.Support.Validation;
using Microsoft.AspNetCore.Mvc;

namespace JicRss.ViewModels;


public class DepartmentFormRequest : FormRequest, IValidatableObject
{
    
    [BindNever] public int? IgnoreDeptId { get; set; }

    
    public override void Prepare()
    {
        DeptCode = (DeptCode ?? "").Trim().ToUpperInvariant();
        DeptPhone = Str.Digits(DeptPhone);
    }

    
    [FromForm(Name = "dept_code")] [Display(Name = "Department code")]
    [Required(ErrorMessage = "Department code is required")]
    [RegularExpression("^[A-Z]{2,10}$", ErrorMessage = "Use 2 to 10 capital letters, e.g. BA")]
    public string? DeptCode { get; set; }

    
    [FromForm(Name = "dept_name")] [Display(Name = "Department name")]
    [Required(ErrorMessage = "Department name is required")] [MaxLength(100)]
    public string? DeptName { get; set; }

    
    [FromForm(Name = "dept_email")] [Display(Name = "Department email")]
    [Required(ErrorMessage = "Department email is required")] [EmailAddress]
    [EndsWith("@jic.edu.sa", ErrorMessage = "Use a college address ending in @jic.edu.sa")] [MaxLength(120)]
    public string? DeptEmail { get; set; }

    
    [FromForm(Name = "dept_phone")] [Display(Name = "Department phone")]
    [Required(ErrorMessage = "Department phone is required")]
    [DigitsBetween(9, 12, ErrorMessage = "Enter the phone number with 9 to 12 digits")]
    public string? DeptPhone { get; set; }

    
    [FromForm(Name = "admin_id")] [Display(Name = "Administrator")]
    [Required(ErrorMessage = "Administrator is required")]
    public int? AdminId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        var db = DbRules.Db(ctx);
        if (!string.IsNullOrEmpty(DeptCode) && Regex.IsMatch(DeptCode, "^[A-Z]{2,10}$") &&
            db.Departments.Any(d => d.DeptCode == DeptCode && d.DeptId != IgnoreDeptId))
            yield return new ValidationResult("Another department already uses this code", new[] { "dept_code" });
        if (!string.IsNullOrEmpty(DeptName) && db.Departments.Any(d => d.DeptName == DeptName && d.DeptId != IgnoreDeptId))
            yield return new ValidationResult("Another department already has this name", new[] { "dept_name" });
        if (AdminId.HasValue && !db.Administrators.Any(a => a.AdminId == AdminId))
            yield return new ValidationResult("Administrator is invalid", new[] { "admin_id" });
    }

    public override Dictionary<string, object?> Validated() => new()
    {
        ["dept_code"] = DeptCode, ["dept_name"] = DeptName, ["dept_email"] = DeptEmail, ["dept_phone"] = DeptPhone, ["admin_id"] = AdminId,
    };
}
