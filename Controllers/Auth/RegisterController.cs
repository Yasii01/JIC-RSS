
using JicRss.Models;
using JicRss.Support;
using JicRss.Support.Mail;
using JicRss.Support.Middleware;
using JicRss.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.Auth;


public class RegisterController : Controller
{
    private readonly Mailer _mail;
    private readonly ILogger<RegisterController> _log;

    public RegisterController(Mailer mail, ILogger<RegisterController> log) { _mail = mail; _log = log; }

    
    [HttpGet("register", Name = "register")]
    [AllowAnonymous]
    [ServiceFilter(typeof(RedirectIfAuthenticated))]
    public async Task<IActionResult> Show()
    {
        return ViewOf("Auth/Register", new Props
        {
            ["departments"] = await Db.Departments.OrderBy(d => d.DeptName).Select(d => new Department { DeptId = d.DeptId, DeptName = d.DeptName }).ToListAsync(),
        });
    }

    
    [HttpPost("register", Name = "register.store")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [ServiceFilter(typeof(RedirectIfAuthenticated))]
    public async Task<IActionResult> Store(RegisterRequest request)
    {
        if (!ValidateForm(request)) return BackWithErrors();
        var d = request.Validated();

        var student = new Student
        {
            StudentUniversityId = (string)d["university_id"]!,
            StudentFname = (string)d["first_name"]!,
            StudentLname = (string)d["last_name"]!,
            StudentEmail = (string)d["email"]!,
            StudentPassword = Hash.Make((string)d["password"]!),
            StudentPhone = (string)d["phone"]!,                      
            StudentAcademicLevel = (byte)(int)d["academic_level"]!,
            StudentIsActive = true,
            DeptId = (int)d["dept_id"]!,
        };
        Db.Students.Add(student);   
        await Db.SaveChangesAsync();

        await AuthManager.LoginAsync(HttpContext, student, 15);   

        try
        {
            await _mail.SendAsync(student.StudentEmail, new AccountCreated(student));
        }
        catch (Exception e)
        {
            _log.LogWarning("Account mail not sent: {Message}", e.Message);
        }

        With("registered", true);
        return RedirectToNamed("register.done");
    }

    
    
    [HttpGet("register/done", Name = "register.done")]
    [Authorize(Roles = "student")]
    public async Task<IActionResult> Done()
    {
        if (!TempData.Has("registered"))
            return Redirect(CurrentUser.Home("student"));

        var student = (Student)(await AuthManager.UserAsync(HttpContext, Db, "student"))!;
        await Db.Entry(student).Reference(s => s.Department).LoadAsync();   
        return ViewOf("Auth/RegisterDone", new Props { ["student"] = student });
    }
}
