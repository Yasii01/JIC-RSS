
using System.ComponentModel.DataAnnotations;
using JicRss.Support.Validation;
using Microsoft.AspNetCore.Mvc;

namespace JicRss.ViewModels;


public class ConfirmSubmitRequest : FormRequest
{
    
    [FromForm(Name = "confirm")] [Display(Name = "Confirmation")]
    [Accepted(ErrorMessage = "Confirm that the information and the documents are correct")]
    public string? Confirm { get; set; }
}
