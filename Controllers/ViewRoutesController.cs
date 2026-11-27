
using JicRss.Support;
using JicRss.Support.Middleware;
using Microsoft.AspNetCore.Authorization;

namespace JicRss.Controllers;






[AllowAnonymous]
public class ViewRoutesController : Controller
{
    
    [HttpGet("", Name = "home")]
    public IActionResult Home() => ViewOf("Public/Home");

    
    [HttpGet("forgot-password", Name = "password.forgot")]
    [ServiceFilter(typeof(RedirectIfAuthenticated))]
    public IActionResult Forgot() => ViewOf("Auth/Forgot");
}
