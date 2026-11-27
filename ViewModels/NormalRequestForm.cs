
using System.ComponentModel.DataAnnotations;
using JicRss.Data;
using JicRss.Models;
using JicRss.Support;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace JicRss.ViewModels;






public class NormalRequestForm : FormRequest, IValidatableObject
{
    
    [BindNever] public Student? Student { get; set; }
    public override bool Authorize() => Student != null;

    
    [FromForm(Name = "draft")] public int? Draft { get; set; }

    
    [FromForm(Name = "action")]
    [Required(ErrorMessage = "Action is required")]
    [AllowedValues("draft", "review")]
    public string? Action { get; set; }

    
    
    [FromForm(Name = "course_id")]
    [Display(Name = "Course")]
    [Required(ErrorMessage = "Choose the course to add")]
    public int? CourseId { get; set; }

    
    [FromForm(Name = "requested_section_id")]
    [Display(Name = "Section")]
    [Required(ErrorMessage = "Choose the section you want to join")]
    public int? RequestedSectionId { get; set; }

    
    [FromForm(Name = "reason")]
    [Display(Name = "Reason")]
    [Required(ErrorMessage = "Choose a reason")]
    public string? Reason { get; set; }

    
    [FromForm(Name = "description")]
    [Display(Name = "Description")]
    [Required(ErrorMessage = "A description of at least 30 characters is required")]
    [MinLength(30, ErrorMessage = "A description of at least 30 characters is required")]
    [MaxLength(500, ErrorMessage = "The description can have at most 500 characters")]
    public string? Description { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        var db = Service<AppDbContext>(ctx);
        var semester = Service<IOptions<JicRssOptions>>(ctx).Value.Semester;
        var errors = new List<ValidationResult>();

        
        if (Reason != null && !NormalRequest.REASONS.Contains(Reason))
            errors.Add(new ValidationResult("Choose a reason", new[] { "reason" }));

        
        var courseOk = CourseId.HasValue && Student != null &&
            db.Courses.Any(c => c.CourseId == CourseId && c.DeptId == Student.DeptId && c.CourseIsActive);
        if (CourseId.HasValue && !courseOk)
            errors.Add(new ValidationResult("Choose a course offered by your department", new[] { "course_id" }));

        
        if (RequestedSectionId.HasValue)
        {
            var section = db.Sections.FirstOrDefault(s => s.SectionId == RequestedSectionId);
            if (section == null || section.CourseId != CourseId || section.SectionSemester != semester)
                errors.Add(new ValidationResult("Choose the section you want to join", new[] { "requested_section_id" }));
            else if (section.IsFull() || section.SectionStatus != "Open")
                errors.Add(new ValidationResult("This section is full — choose another one", new[] { "requested_section_id" }));
        }

        
        if (Student != null && CourseId.HasValue && !errors.Any(e => e.MemberNames.Contains("course_id")))
        {
            var registered = db.Enrollments.Any(e => e.StudentId == Student.StudentId && e.EnrollStatus == "Registered"
                && e.Section!.CourseId == CourseId);
            if (registered)
                errors.Add(new ValidationResult("You are already registered in this course", new[] { "course_id" }));
        }
        return errors;
    }

    public override Dictionary<string, object?> Validated() => new()
    {
        ["action"] = Action, ["course_id"] = CourseId, ["requested_section_id"] = RequestedSectionId,
        ["reason"] = Reason, ["description"] = Description,
    };
}
