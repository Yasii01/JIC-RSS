
using JicRss.Models;
using JicRss.Models.Concerns;
using JicRss.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;



namespace JicRss.Controllers.StudentArea;





[Authorize(Roles = "student")]
public abstract class StudentController : Controller
{
    protected async Task<Student> StudentAsync()
        => (Student)(await AuthManager.UserAsync(HttpContext, Db, "student"))!;   

    
    protected async Task<IsRequest> Own(string type, int id)
    {
        var studentId = (await StudentAsync()).StudentId;
        IsRequest? found = type switch
        {
            "normal" => await Db.NormalRequests.FirstOrDefaultAsync(r => r.NreqId == id && r.StudentId == studentId),
            "special" => await Db.SpecialRequests.FirstOrDefaultAsync(r => r.SreqId == id && r.StudentId == studentId),
            _ => throw Abort(404),
        };

        return found ?? throw Abort(404);   
    }

    protected async Task<IsRequest?> OwnDraft(string type, int? id)
    {
        if (!id.HasValue || id == 0)
            return null;
        var r = await Own(type, id.Value);
        AbortUnless(r.Status == "Draft", 404);

        return r;
    }
}
