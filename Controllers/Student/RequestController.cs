
using JicRss.Models;
using JicRss.Models.Concerns;
using JicRss.Support;
using JicRss.Support.Services;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.StudentArea;


public class RequestController : StudentController
{
    public const int PER_PAGE = 10;

    public static readonly IReadOnlyDictionary<string, string> FILTERS = new Dictionary<string, string>
    {
        ["all"] = "All", ["normal"] = "Normal", ["special"] = "Special", ["open"] = "Still open", ["closed"] = "Closed",
    };

    
    
    [HttpGet("student/requests", Name = "student.requests.index")]
    public async Task<IActionResult> Index(string? filter, string? q)
    {
        var all = await StudentRequests.AllAsync(Db, await StudentAsync());
        var test = new Dictionary<string, Func<IsRequest, bool>>
        {
            ["all"] = r => true,
            ["normal"] = r => !r.IsSpecial(),
            ["special"] = r => r.IsSpecial(),
            ["open"] = StudentRequests.IsOpen,
            ["closed"] = StudentRequests.IsClosed,
        };
        filter = filter != null && test.ContainsKey(filter) ? filter : "all";
        var counts = test.ToDictionary(kv => kv.Key, kv => all.Count(kv.Value));

        q = (q ?? "").Trim();
        var rows = all.Where(test[filter]).Where(r => q == ""
            || r.Number.Contains(q, StringComparison.OrdinalIgnoreCase)
            || r.Course!.CourseCode.Contains(q, StringComparison.OrdinalIgnoreCase)
            || r.Course!.CourseName.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        var paginator = Paginator<IsRequest>.Of(rows, PER_PAGE, Request, "filter", "q");

        return ViewOf("Student/Requests/Index", new Props
        {
            ["paginator"] = paginator, ["counts"] = counts, ["filter"] = filter, ["q"] = q, ["total"] = all.Count,
        });
    }

    
    
    [HttpGet("student/requests/{type:regex(^(normal|special)$)}/{id:int}", Name = "student.requests.show")]
    public async Task<IActionResult> Show(string type, int id, [FromServices] QueueService queue, [FromServices] RequestService requests)
    {
        var r = await Own(type, id);
        if (r.Status == "Draft")
            return RedirectToNamed("student.requests.new." + type, new { draft = id });
        await Db.LoadAsync(r, type == "special"
            ? new[] { "Course", "Student.Department", "Advisor", "Hod", "Coordinator", "Documents", "History" }
            : new[] { "Course", "Student.Department", "RequestedSection", "CurrentSection", "Coordinator", "History" });

        var student = await StudentAsync();
        var ticket = await queue.LiveTicket(student);
        Section? section = null;
        if (r.Status == "Completed")   
        {
            section = type == "special"
                ? (await Db.Enrollments.Include(e => e.Section)
                    .Where(e => e.StudentId == student.StudentId && e.EnrollStatus == "Registered" && e.CoordId == r.CoordId
                                && e.Section!.CourseId == r.CourseId)
                    .OrderByDescending(e => e.EnrollRegisteredDate).FirstOrDefaultAsync())?.Section   
                : ((NormalRequest)r).RequestedSection;
        }

        return ViewOf("Student/Requests/Show", new Props
        {
            ["r"] = r,
            ["timeline"] = Timeline.For(r),
            ["section"] = section,
            ["ticket"] = ticket,
            ["queue"] = ticket != null ? new Props { ["position"] = await queue.Position(ticket), ["wait"] = await queue.EstimatedWait(ticket) } : null,
            ["advisor"] = type == "special" ? ((SpecialRequest)r).Advisor ?? await requests.AdvisorFor(student) : null,
            ["head"] = type == "special" ? ((SpecialRequest)r).Hod ?? r.Student!.Department!.Head : null,
            ["coordinator"] = type == "normal" ? ((NormalRequest)r).Coordinator ?? await requests.CoordinatorFor(student) : null,
            ["canCancel"] = new[] { "New", "With Advisor" }.Contains(r.Status),
        });
    }

    
    [HttpPost("student/requests/{type:regex(^(normal|special)$)}/{id:int}/cancel", Name = "student.requests.cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(string type, int id, [FromServices] StatusService status)
    {
        var r = await Own(type, id);
        AbortUnless(new[] { "New", "With Advisor" }.Contains(r.Status), 403);
        await status.Cancel(r);

        With("ok", new[] { "Request " + r.Number + " cancelled.", "It will not be reviewed. You can send a new request at any time." });
        return RedirectToNamed("student.requests.show", new { type, id });
    }

    
    
    [HttpGet("student/documents/{doc:int}", Name = "student.documents.show")]
    public async Task<IActionResult> Document(int doc, [FromServices] IWebHostEnvironment env)
    {
        var d = await Db.SpecialRequestDocuments.Include(x => x.Request).FirstOrDefaultAsync(x => x.DocId == doc) ?? throw Abort(404);   
        AbortUnless(d.Request!.StudentId == (await StudentAsync()).StudentId, 404);
        var path = Path.Combine(env.WebRootPath, "storage", RequestService.DiskPath(d));
        AbortUnless(System.IO.File.Exists(path), 404, "This document is not available on the server.");

        return PhysicalFile(path, "application/octet-stream", d.DocFileName);   
    }

    
    
    [HttpGet("student/requests/special/{id:int}/decision", Name = "student.requests.decision")]
    public async Task<IActionResult> Decision(int id)
    {
        var r = await Own("special", id);
        AbortUnless(new[] { "Accepted", "Completed" }.Contains(r.Status), 404);
        await Db.LoadAsync(r, "Course", "Student.Department", "Advisor", "Hod", "Coordinator");

        return ViewOf("Print/Decision", new Props { ["r"] = r });
    }

    
    
    [HttpGet("student/requests/{type:regex(^(normal|special)$)}/{id:int}/print", Name = "student.requests.print")]
    public async Task<IActionResult> Print(string type, int id)
    {
        var r = await Own(type, id);
        AbortIf(r.Status == "Draft", 404);
        await Db.LoadAsync(r, type == "special"
            ? new[] { "Course", "Student.Department", "Advisor", "Hod", "Coordinator", "Documents", "History" }
            : new[] { "Course", "Student.Department", "RequestedSection", "Coordinator", "History" });

        return ViewOf("Print/Request", new Props { ["r"] = r });
    }
}
