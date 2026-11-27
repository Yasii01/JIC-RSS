
using System.ComponentModel.DataAnnotations;
using JicRss.Data;
using JicRss.Models;
using JicRss.Support.Validation;
using Microsoft.AspNetCore.Mvc;

namespace JicRss.ViewModels;






public class SpecialRequestForm : FormRequest, IValidatableObject
{
    public const int MAX_FILES = 5;

    
    [BindNever] public Student? Student { get; set; }
    public override bool Authorize() => Student != null;

    
    [FromForm(Name = "draft")] public int? Draft { get; set; }

    
    [FromForm(Name = "action")] [Required(ErrorMessage = "Action is required")] [AllowedValues("draft", "review")]
    public string? Action { get; set; }

    
    [FromForm(Name = "case_type")] [Display(Name = "Case type")] [Required(ErrorMessage = "Choose the case type")]
    public string? CaseType { get; set; }

    
    [FromForm(Name = "course_id")] [Display(Name = "Course")] [Required(ErrorMessage = "Choose the course")]
    public int? CourseId { get; set; }

    
    [FromForm(Name = "description")] [Display(Name = "Description")]
    [Required(ErrorMessage = "A description of at least 30 characters is required")]
    [MinLength(30, ErrorMessage = "A description of at least 30 characters is required")]
    [MaxLength(500, ErrorMessage = "The description can have at most 500 characters")]
    public string? Description { get; set; }

    
    
    
    [FromForm(Name = "documents")] [Display(Name = "Supporting documents")]
    [Mimes("pdf", "jpg", "jpeg", "png", ErrorMessage = "Each document must be a PDF, JPG or PNG file")]
    [MaxFileSizeKb(5120, ErrorMessage = "A document is larger than 5 MB")]
    public List<IFormFile> Documents { get; set; } = new();

    
    [FromForm(Name = "remove_docs")] public List<int> RemoveDocs { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        var db = DbRules.Db(ctx);

        
        if (CaseType != null && !SpecialRequest.CASE_TYPES.Contains(CaseType))
            yield return new ValidationResult("Choose the case type", new[] { "case_type" });

        
        if (CourseId.HasValue && !(Student != null && db.Courses.Any(c => c.CourseId == CourseId && c.DeptId == Student.DeptId && c.CourseIsActive)))
            yield return new ValidationResult("Choose a course offered by your department", new[] { "course_id" });

        if (Documents.Count > MAX_FILES)
            yield return new ValidationResult("Attach at most 5 documents", new[] { "documents" });

        
        var draft = Draft.HasValue && Student != null
            ? db.SpecialRequests.FirstOrDefault(r => r.SreqId == Draft && r.StudentId == Student.StudentId && r.SreqStatus == "Draft")
            : null;
        var kept = draft != null ? db.SpecialRequestDocuments.Count(d => d.SreqId == draft.SreqId && !RemoveDocs.Contains(d.DocId)) : 0;
        var total = kept + Documents.Count;
        if (Action == "review" && total < 1)
            yield return new ValidationResult("Attach at least one supporting document", new[] { "documents" });
        if (total > MAX_FILES)
            yield return new ValidationResult("Attach at most 5 documents", new[] { "documents" });
    }

    public override Dictionary<string, object?> Validated() => new()
    {
        ["action"] = Action, ["case_type"] = CaseType, ["course_id"] = CourseId, ["description"] = Description,
        ["documents"] = Documents, ["remove_docs"] = RemoveDocs,
    };
}
