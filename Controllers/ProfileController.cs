
using JicRss.Models;
using JicRss.Support;
using JicRss.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers;







[Authorize]
public class ProfileController : Controller
{
    
    [HttpGet("student/profile", Name = "student.profile")]
    [HttpGet("advisor/profile", Name = "advisor.profile")]
    [HttpGet("hod/profile", Name = "hod.profile")]
    [HttpGet("coordinator/profile", Name = "coordinator.profile")]
    [HttpGet("admin/profile", Name = "admin.profile")]
    public async Task<IActionResult> Show()
    {
        var user = (await CurrentAccountAsync())!;
        if (user.Role != "admin")
            await LoadDepartment(user);   

        return ViewOf("Profile/Show", new Props { ["user"] = user, ["p"] = user.Prefix, ["role"] = user.Role });
    }

    
    [HttpPut("student/profile", Name = "student.profile.update")]
    [HttpPut("advisor/profile", Name = "advisor.profile.update")]
    [HttpPut("hod/profile", Name = "hod.profile.update")]
    [HttpPut("coordinator/profile", Name = "coordinator.profile.update")]
    [HttpPut("admin/profile", Name = "admin.profile.update")]
    [HttpPost("student/profile")] [HttpPost("advisor/profile")] [HttpPost("hod/profile")] [HttpPost("coordinator/profile")] [HttpPost("admin/profile")]   
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(ProfileUpdateRequest request)
    {
        var user = (await CurrentAccountAsync())!;
        request.User = user;
        if (!ValidateForm(request)) return BackWithErrors();
        var data = request.Validated();

        user.Phone = (string)data["phone"]!;                                       
        if (!string.IsNullOrEmpty((string?)data["password"]))
            user.PasswordHash = Hash.Make((string)data["password"]!);              
        await Db.SaveChangesAsync();                                               

        With("ok", new[] { "Your profile has been updated.", !string.IsNullOrEmpty((string?)data["password"]) ? "Use your new password the next time you log in." : "" });
        return Back();
    }

    private async Task LoadDepartment(Account user)
    {
        switch (user)
        {
            case Student s: await Db.Entry(s).Reference(x => x.Department).LoadAsync(); break;
            case AcademicAdvisor a: await Db.Entry(a).Reference(x => x.Department).LoadAsync(); break;
            case HeadOfDepartment h: await Db.Entry(h).Reference(x => x.Department).LoadAsync(); break;
            case SchedulingCoordinator c: await Db.Entry(c).Reference(x => x.Department).LoadAsync(); break;
        }
    }
}
