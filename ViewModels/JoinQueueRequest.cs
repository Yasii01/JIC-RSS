
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace JicRss.ViewModels;


public class JoinQueueRequest : FormRequest
{
    
    
    [FromForm(Name = "ticket_reason")] [Display(Name = "Reason for joining the queue")]
    [Required(ErrorMessage = "Write why you want to talk to the coordinator")]
    [MinLength(5, ErrorMessage = "Write why you want to talk to the coordinator")]
    [MaxLength(200, ErrorMessage = "Keep the reason under 200 characters")]
    public string? TicketReason { get; set; }

    public override Dictionary<string, object?> Validated() => new() { ["ticket_reason"] = TicketReason };
}
