
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using JicRss.Support.Validation;

namespace JicRss.ViewModels;


public class ApplyRequest : FormRequest, IValidatableObject
{
    

    
    [FromForm(Name = "action")]
    [Required(ErrorMessage = "Action is required")]
    [AllowedValues("complete", "save", ErrorMessage = "Action is invalid")]
    public string? Action { get; set; }

    
    
    [FromForm(Name = "section_id")]
    [Display(Name = "Section to register")]
    [RequiredIf("Action", "complete", ErrorMessage = "Choose the section to register")]
    public int? SectionId { get; set; }

    
    
    [FromForm(Name = "coordinator_comment")]
    [Display(Name = "Note for the student")]
    [MaxLength(500, ErrorMessage = "The note can have at most 500 characters")]
    public string? CoordinatorComment { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) => Array.Empty<ValidationResult>();

    public override Dictionary<string, object?> Validated() => new()
    {
        ["action"] = Action, ["section_id"] = SectionId, ["coordinator_comment"] = CoordinatorComment,
    };
}
