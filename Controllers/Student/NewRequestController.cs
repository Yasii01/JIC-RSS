
using JicRss.Models;
using JicRss.Models.Concerns;
using JicRss.Support;
using JicRss.Support.Services;
using JicRss.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.StudentArea;


public class NewRequestController : StudentController
{
    private readonly RequestService _requests;

    public NewRequestController(RequestService requests) { _requests = requests; }

    
    
    [HttpGet("student/requests/new", Name = "student.requests.new")]
    public IActionResult Type() => ViewOf("Student/New/Type");

    
    
    [HttpGet("student/requests/new/normal", Name = "student.requests.new.normal")]
    public async Task<IActionResult> NormalForm(int? draft)
    {
        var student = await StudentAsync();
        await Db.LoadAsync(student, "Department");
        var registered = await Db.Enrollments.Where(e => e.StudentId == student.StudentId && e.EnrollStatus == "Registered")
            .Select(e => e.Section!.CourseId).ToListAsync();   
        var semester = Config.Semester;

        
        var courses = await Db.Courses.Where(c => c.DeptId == student.DeptId && c.CourseIsActive)
            .Where(c => !registered.Contains(c.CourseId))
            .Where(c => c.Sections.Any(s => s.SectionSemester == semester))                       
            .Include(c => c.Sections.Where(s => s.SectionSemester == semester).OrderBy(s => s.SectionNumber))
            .OrderBy(c => c.CourseCode).ToListAsync();

        return ViewOf("Student/New/Normal", new Props
        {
            ["student"] = student,
            ["draft"] = await OwnDraft("normal", draft),
            ["courses"] = courses,
        });
    }

    
    [HttpPost("student/requests/new/normal", Name = "student.requests.new.normal.save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NormalSave(NormalRequestForm form)
    {
        var student = await StudentAsync();
        form.Student = student;
        if (!ValidateForm(form)) return BackWithErrors();
        var draft = (NormalRequest?)await OwnDraft("normal", form.Draft);
        var r = await _requests.SaveNormal(student, form.Validated(), draft);

        return AfterSave(r, form.Action!);
    }

    
    
    [HttpGet("student/requests/new/special", Name = "student.requests.new.special")]
    public async Task<IActionResult> SpecialForm(int? draft)
    {
        var student = await StudentAsync();
        await Db.LoadAsync(student, "Department");
        var d = await OwnDraft("special", draft);
        if (d != null) await Db.LoadAsync(d, "Documents");   

        return ViewOf("Student/New/Special", new Props
        {
            ["student"] = student,
            ["draft"] = d,
            ["courses"] = await Db.Courses.Where(c => c.DeptId == student.DeptId && c.CourseIsActive).OrderBy(c => c.CourseCode).ToListAsync(),
        });
    }

    
    [HttpPost("student/requests/new/special", Name = "student.requests.new.special.save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SpecialSave(SpecialRequestForm form)
    {
        var student = await StudentAsync();
        form.Student = student;
        if (!ValidateForm(form)) return BackWithErrors();
        var draft = (SpecialRequest?)await OwnDraft("special", form.Draft);
        var r = await _requests.SaveSpecial(student, form.Validated(), form.Documents, form.RemoveDocs, draft);

        return AfterSave(r, form.Action!);
    }

    
    
    [HttpGet("student/requests/{type:regex(^(normal|special)$)}/{id:int}/review", Name = "student.requests.new.review")]
    public async Task<IActionResult> Review(string type, int id)
    {
        var r = (await OwnDraft(type, id))!;
        await Db.LoadAsync(r, type == "special" ? new[] { "Course", "Documents" } : new[] { "Course", "RequestedSection" });
        var student = await StudentAsync();
        await Db.LoadAsync(student, "Department");

        return ViewOf("Student/New/Review", new Props
        {
            ["r"] = r,
            ["student"] = student,
            ["advisor"] = type == "special" ? await _requests.AdvisorFor(student) : null,
        });
    }

    
    [HttpPost("student/requests/{type:regex(^(normal|special)$)}/{id:int}/submit", Name = "student.requests.new.submit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(ConfirmSubmitRequest request, string type, int id)
    {
        var r = (await OwnDraft(type, id))!;
        if (!ValidateForm(request)) return BackWithErrors();
        if (r is SpecialRequest s && await Db.SpecialRequestDocuments.CountAsync(d => d.SreqId == s.SreqId) < 1)
            return RedirectWithErrors("student.requests.new.special", new { draft = s.SreqId },
                new Dictionary<string, string[]> { ["documents"] = new[] { "Attach at least one supporting document" } });
        await _requests.Submit(r);

        return RedirectToNamed("student.requests.new.sent", new { type, id });
    }

    
    
    [HttpGet("student/requests/{type:regex(^(normal|special)$)}/{id:int}/sent", Name = "student.requests.new.sent")]
    public async Task<IActionResult> Sent(string type, int id)
    {
        var r = await Own(type, id);
        AbortIf(r.Status == "Draft", 404);
        await Db.LoadAsync(r, type == "special" ? new[] { "Course", "Advisor" } : new[] { "Course", "RequestedSection" });
        var student = await StudentAsync();
        await Db.LoadAsync(student, "Department");

        return ViewOf("Student/New/Sent", new Props { ["r"] = r, ["student"] = student });
    }

    
    
    [HttpDelete("student/requests/{type:regex(^(normal|special)$)}/{id:int}/draft", Name = "student.requests.new.delete")]
    [HttpPost("student/requests/{type:regex(^(normal|special)$)}/{id:int}/draft")]   
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DestroyDraft(string type, int id)
    {
        var r = (await OwnDraft(type, id))!;
        var number = r.Number;
        await _requests.DeleteDraft(r);

        With("ok", new[] { "Draft " + number + " deleted.", "" });
        return RedirectToNamed("student.requests.index");
    }

    private IActionResult AfterSave(IsRequest r, string action)
    {
        if (action == "draft")
        {
            With("ok", new[] { "Draft " + r.Number + " saved.", "You can finish it and send it from this list." });
            return RedirectToNamed("student.requests.index");
        }

        return RedirectToNamed("student.requests.new.review", new { type = r.TypeSlug, id = r.Key });
    }
}
