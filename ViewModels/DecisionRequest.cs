
using System.ComponentModel.DataAnnotations;
using JicRss.Support.Validation;
using Microsoft.AspNetCore.Mvc;

namespace JicRss.ViewModels;







public class DecisionRequest : FormRequest, IValidatableObject
{
    

    
    public bool IsReject { get; set; }

    
    public bool IsCoordinatorRoute { get; set; }

    
    [FromForm(Name = "comment")]
    [Display(Name = "Comment")]
    [MaxLength(500, ErrorMessage = "The comment can have at most 500 characters")]
    public string? Comment { get; set; }

    
    [FromForm(Name = "rejection_reason")]
    [Display(Name = "Reason for rejection")]
    [MaxLength(500, ErrorMessage = "The reason can have at most 500 characters")]
    public string? RejectionReason { get; set; }

    
    [FromForm(Name = "signature_confirm")]
    [Display(Name = "Signature confirmation")]
    public string? SignatureConfirm { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        const string signatureMessage = "Confirm the decision to authorise your digital signature";
        const string reasonMessage = "A reason of at least 20 characters is required before a request can be rejected";

        if (IsReject)
        {
            if (string.IsNullOrWhiteSpace(RejectionReason) || RejectionReason.Length < 20)
                yield return new ValidationResult(reasonMessage, new[] { "rejection_reason" });
            
            if (!IsCoordinatorRoute && !AcceptedAttribute.Check(SignatureConfirm))
                yield return new ValidationResult(signatureMessage, new[] { "signature_confirm" });
            yield break;
        }

        if (!AcceptedAttribute.Check(SignatureConfirm))
            yield return new ValidationResult(signatureMessage, new[] { "signature_confirm" });
    }

    public override Dictionary<string, object?> Validated() => IsReject
        ? new() { ["rejection_reason"] = RejectionReason }
        : new() { ["comment"] = Comment };
}
