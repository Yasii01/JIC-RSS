
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using JicRss.Support.Validation;
using Microsoft.AspNetCore.Mvc;

namespace JicRss.ViewModels;


public class CourseFormRequest : FormRequest, IValidatableObject
{
    
    [BindNever] public int? IgnoreCourseId { get; set; }

    
    public override void Prepare() => CourseCode = Regex.Replace((CourseCode ?? "").Trim(), @"\s+", " ").ToUpperInvariant();

    
    [FromForm(Name = "course_code")] [Display(Name = "Course code")]
    [Required(ErrorMessage = "Course code is required")]
    [RegularExpression(@"^[A-Z]{2,4} \d{3}$", ErrorMessage = "Use the form ABC 123 — 2 to 4 capital letters, a space and 3 digits")]
    public string? CourseCode { get; set; }

    
    [FromForm(Name = "course_name")] [Display(Name = "Course name")]
    [Required(ErrorMessage = "Course name is required")] [MaxLength(120)]
    public string? CourseName { get; set; }

    
    [FromForm(Name = "course_credit_hours")] [Display(Name = "Credit hours")]
    [Required(ErrorMessage = "Credit hours is required")] [Range(0, 6)]
    public int? CourseCreditHours { get; set; }

    
    [FromForm(Name = "course_level")] [Display(Name = "Level")]
    [Required(ErrorMessage = "Level is required")] [Range(1, 10)]
    public int? CourseLevel { get; set; }

    
    [FromForm(Name = "dept_id")] [Display(Name = "Department")]
    [Required(ErrorMessage = "Department is required")]
    public int? DeptId { get; set; }

    
    [FromForm(Name = "course_is_active")] public bool CourseIsActive { get; set; }

    
    [FromForm(Name = "prerequisites")] [Display(Name = "Prerequisites")]
    public List<int> Prerequisites { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        var db = DbRules.Db(ctx);
        if (!string.IsNullOrEmpty(CourseCode) && db.Courses.Any(c => c.CourseCode == CourseCode && c.CourseId != IgnoreCourseId))
            yield return new ValidationResult("Another course already uses this code", new[] { "course_code" });
        if (DeptId.HasValue && !db.Departments.Any(d => d.DeptId == DeptId))
            yield return new ValidationResult("Department is invalid", new[] { "dept_id" });
        foreach (var p in Prerequisites)
        {
            if (IgnoreCourseId.HasValue && p == IgnoreCourseId)
                yield return new ValidationResult("A course cannot be its own prerequisite", new[] { "prerequisites.*" });
            else if (!db.Courses.Any(c => c.CourseId == p))
                yield return new ValidationResult("Prerequisites is invalid", new[] { "prerequisites.*" });
        }
    }

    public override Dictionary<string, object?> Validated() => new()
    {
        ["course_code"] = CourseCode, ["course_name"] = CourseName, ["course_credit_hours"] = CourseCreditHours,
        ["course_level"] = CourseLevel, ["dept_id"] = DeptId, ["course_is_active"] = CourseIsActive, ["prerequisites"] = Prerequisites,
    };
}
