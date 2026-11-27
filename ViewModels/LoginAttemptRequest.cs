
using System.ComponentModel.DataAnnotations;
using JicRss.Support.Validation;
using Microsoft.AspNetCore.Mvc;

namespace JicRss.ViewModels;


public class LoginAttemptRequest : FormRequest
{
    public override void Prepare() => Email = (Email ?? "").Trim().ToLowerInvariant();

    
    
    [FromForm(Name = "email")] [Display(Name = "University email")]
    [Required(ErrorMessage = "University email is required")]
    [EmailAddress(ErrorMessage = "Use your college address ending in @jic.edu.sa")]
    [EndsWith("@jic.edu.sa", ErrorMessage = "Use your college address ending in @jic.edu.sa")]
    public string? Email { get; set; }

    
    [FromForm(Name = "password")] [Display(Name = "Password")]
    [Required(ErrorMessage = "Password is required")]
    public string? Password { get; set; }

    
    [FromForm(Name = "remember")] public bool Remember { get; set; }

    public override Dictionary<string, object?> Validated() => new() { ["email"] = Email, ["password"] = Password };
}
