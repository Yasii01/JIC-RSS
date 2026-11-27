
using System.Security.Cryptography;
using System.Text;
using JicRss.Data;
using JicRss.Models;
using JicRss.Support;
using JicRss.Support.Middleware;
using JicRss.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace JicRss.Controllers.Auth;











[AllowAnonymous]
public class LoginController : Controller
{
    public const int FREE_TRIES = 3;
    public static readonly int[] COOLDOWNS = { 30, 60, 120, 300, 900 };   
    public const int MEMORY_MINUTES = 60;                                  

    
    public static readonly Type[] ACCOUNTS =
    {
        typeof(Student), typeof(AcademicAdvisor), typeof(HeadOfDepartment), typeof(SchedulingCoordinator), typeof(Administrator),
    };

    
    public const string EMAIL_COOKIE = "rss_email";

    private readonly IMemoryCache _cache;

    public LoginController(IMemoryCache cache) { _cache = cache; }

    
    [HttpGet("login", Name = "login")]
    [ServiceFilter(typeof(RedirectIfAuthenticated))]
    public IActionResult Show()
    {
        var email = TempData.Old("email", Request.Cookies[EMAIL_COOKIE]);
        long until = email != null && _cache.TryGetValue(Keys(email, Ip())["wait"], out long u) ? u : 0;

        return ViewOf("Auth/Login", new Props
        {
            ["rememberedEmail"] = Request.Cookies[EMAIL_COOKIE],
            ["waitUntil"] = until > DateTimeOffset.UtcNow.ToUnixTimeSeconds() ? until : (long?)null,
        });
    }

    
    [HttpPost("login", Name = "login.attempt")]
    [ValidateAntiForgeryToken]
    [ServiceFilter(typeof(RedirectIfAuthenticated))]
    public async Task<IActionResult> Login(LoginAttemptRequest form, string? returnUrl = null)
    {
        if (!ValidateForm(form)) return BackWithErrors();

        var email = form.Email!;
        var keys = Keys(email, Ip());

        if (WaitingFor(keys) > 0)   
        {
            TempData.PutOld(new Dictionary<string, string?> { ["email"] = email });
            With("login_wait", true);
            return Back();
        }

        var account = await Find(Db, email);
        if (account == null || !Hash.Check(form.Password!, account.GetAuthPassword()))
            return Failed(email, keys);
        if (!account.IsActive())
        {
            TempData.PutOld(new Dictionary<string, string?> { ["email"] = email });   
            With("login_inactive", true);
            return Back();
        }

        _cache.Remove(keys["count"]);
        _cache.Remove(keys["wait"]);
        await AuthManager.LogoutAsync(HttpContext);   
        await AuthManager.LoginAsync(HttpContext, account, 15);   
        

        if (form.Remember)
            Response.Cookies.Append(EMAIL_COOKIE, email, new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(5) });   
        else
            Response.Cookies.Delete(EMAIL_COOKIE);
        var role = AppShell.TAGS.TryGetValue(account.Role, out var tag) && tag != null ? tag : "Student";

        With("welcome", new[] { "You are logged in as " + role.ToLowerInvariant() + ".",
            "Welcome back, " + account.FirstName + ". Your session closes after 15 minutes without activity." });

        
        return Redirect(!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : CurrentUser.Home(account.Role));
    }

    
    [HttpPost("logout", Name = "logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await AuthManager.LogoutAsync(HttpContext);   
        HttpContext.Session.Clear();                   

        With("logged_out", true);
        return RedirectToNamed("login");
    }

    
    public static async Task<Account?> Find(AppDbContext db, string email)
    {
        foreach (var model in ACCOUNTS)
        {
            Account? account = model.Name switch
            {
                nameof(Student) => await db.Students.FirstOrDefaultAsync(a => a.StudentEmail == email),
                nameof(AcademicAdvisor) => await db.AcademicAdvisors.FirstOrDefaultAsync(a => a.AdvisorEmail == email),
                nameof(HeadOfDepartment) => await db.HeadsOfDepartment.FirstOrDefaultAsync(a => a.HodEmail == email),
                nameof(SchedulingCoordinator) => await db.SchedulingCoordinators.FirstOrDefaultAsync(a => a.CoordEmail == email),
                _ => await db.Administrators.FirstOrDefaultAsync(a => a.AdminEmail == email),
            };
            if (account != null)
                return account;
        }

        return null;
    }

    
    public static int CooldownFor(int failures)
    {
        if (failures <= FREE_TRIES)
            return 0;

        return COOLDOWNS[Math.Min(failures - FREE_TRIES - 1, COOLDOWNS.Length - 1)];
    }

    private IActionResult Failed(string email, Dictionary<string, string> keys)
    {
        var count = (_cache.TryGetValue(keys["count"], out int c) ? c : 0) + 1;
        _cache.Set(keys["count"], count, TimeSpan.FromMinutes(MEMORY_MINUTES));

        var wait = CooldownFor(count);
        if (wait != 0)
            _cache.Set(keys["wait"], DateTimeOffset.UtcNow.AddSeconds(wait).ToUnixTimeSeconds(), TimeSpan.FromSeconds(wait));

        TempData.PutOld(new Dictionary<string, string?> { ["email"] = email });   
        TempData.PutErrors(new Dictionary<string, string[]> { ["password"] = new[] { "Check your password and try again" } });
        With("login_failed", true);
        return Back();
    }

    private long WaitingFor(Dictionary<string, string> keys)
        => Math.Max(0, (_cache.TryGetValue(keys["wait"], out long until) ? until : 0) - DateTimeOffset.UtcNow.ToUnixTimeSeconds());

    private static Dictionary<string, string> Keys(string email, string? ip)
    {
        var id = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(email.ToLowerInvariant() + "|" + ip))).ToLowerInvariant();

        return new() { ["count"] = "login-fails:" + id, ["wait"] = "login-wait:" + id };
    }

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
