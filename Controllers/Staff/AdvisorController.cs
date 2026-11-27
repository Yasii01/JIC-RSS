
using JicRss.Models;
using JicRss.Support;
using JicRss.Support.Exceptions;
using JicRss.Support.Services;
using JicRss.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.Staff;


[Authorize(Roles = "advisor")]
public class AdvisorController : StaffController
{
    private readonly DecisionService _decisions;

    public AdvisorController(DecisionService decisions) { _decisions = decisions; }

    
    
    
    
    
    
    [HttpGet("advisor", Name = "advisor.dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var me = (AcademicAdvisor)await Me();
        await Db.LoadAsync(me, "Department");
        var start = Config.SemesterStartDate.StartOfDay();
        var all = await StaffRequests.Query(Db, "advisor", me.DeptId).ToListAsync();
        var term = all.Where(r => r.SreqSubmittedDate >= start).ToList();
        int Bucket(string b) => term.Count(r => StaffRequests.Bucket(r, "advisor") == b);

        var waiting = all.Where(r => r.SreqStatus == "With Advisor").OrderBy(r => r.SreqSubmittedDate).ToList();
        var decided = term.Where(r => r.SreqAdvisorDecisionDate != null).ToList();
        double? avg = decided.Count == 0 ? null
            : Math.Round(decided.Average(r => (r.SreqAdvisorDecisionDate!.Value - r.SreqSubmittedDate!.Value).TotalMinutes / 1440), 1, MidpointRounding.AwayFromZero);

        var kpi = new Props
        {
            ["waiting"] = waiting.Count, ["overdue"] = Bucket("overdue"),
            ["accepted"] = Bucket("accepted"), ["rejected"] = Bucket("rejected"), ["avg_days"] = avg,
        };

        var months = Enumerable.Range(0, 6).Select(i => 5 - i).Select(i => Clock.Now.StartOfMonth().AddMonths(-i)).ToList();   
        var bars = months.Select(m => (m.ToString("MMM"), all.Count(r => r.SreqSubmittedDate!.Value.ToString("yyyy-MM") == m.ToString("yyyy-MM")))).ToList();

        return ViewOf("Staff/Advisor/Dashboard", new Props
        {
            ["me"] = me,
            ["kpi"] = kpi,
            ["donut"] = new List<Props>
            {
                new() { ["value"] = kpi["accepted"], ["color"] = "#148A66", ["label"] = "Accepted" },
                new() { ["value"] = kpi["waiting"], ["color"] = "#F2C14E", ["label"] = "Waiting" },
                new() { ["value"] = kpi["rejected"], ["color"] = "#D92D20", ["label"] = "Rejected" },
            },
            ["bars"] = bars,
            ["range"] = months.First().ToString("MMM") + " – " + months.Last().ToString("MMM yyyy"),
            ["cases"] = term.GroupBy(r => r.SreqCaseType).Select(g => (Key: g.Key, Count: g.Count())).OrderByDescending(x => x.Count).ToList(),   
            ["total"] = term.Count,
            ["waiting"] = waiting.Take(5).ToList(),
        });
    }

    
    
    [HttpGet("advisor/requests", Name = "advisor.requests.index")]
    public async Task<IActionResult> Index(string? filter, string? q)
        => ViewOf("Staff/Requests/Index", (await Listing("advisor", filter, q)).Plus(new Props
        {
            ["crumb"] = "Special requests",
            ["heading"] = "Requests of my department",
            ["base"] = "advisor.requests",
        }));

    
    
    [HttpGet("advisor/decisions", Name = "advisor.decisions")]
    public async Task<IActionResult> Decisions(string? filter, string? q)
        => ViewOf("Staff/Decisions", (await Decided("advisor", filter, q)).Plus(new Props { ["base"] = "advisor" }));

    
    
    [HttpGet("advisor/students", Name = "advisor.students")]
    public async Task<IActionResult> Students(string? q, int page = 1)
    {
        var me = await Me();
        q = (q ?? "").Trim();
        var query = Db.Students.Where(s => s.DeptId == me.DeptIdValue && s.StudentIsActive);
        if (q != "")
            query = query.Where(s => s.StudentUniversityId.Contains(q) || s.StudentFname.Contains(q) || s.StudentLname.Contains(q));
        var rows = await query.OrderByDescending(s => s.StudentAcademicLevel).ThenBy(s => s.StudentFname).PaginateAsync(PER_PAGE, page, Request);

        
        var ids = rows.Items.Select(s => s.StudentId).ToList();
        var open = await Db.SpecialRequests.Where(r => ids.Contains(r.StudentId) && SpecialRequest.OPEN.Contains(r.SreqStatus))
            .GroupBy(r => r.StudentId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var sent = await Db.SpecialRequests.Where(r => ids.Contains(r.StudentId) && r.SreqStatus != "Draft")
            .GroupBy(r => r.StudentId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);

        return ViewOf("Staff/Advisor/Students", new Props { ["rows"] = rows, ["q"] = q, ["open_count"] = open, ["sent_count"] = sent });
    }

    
    [HttpGet("advisor/requests/export", Name = "advisor.requests.export")]
    public async Task<IActionResult> Export(string? filter, string? q)
        => StaffRequests.Csv((await Listing("advisor", filter, q)).Get<List<SpecialRequest>>("rows"), "advisor");

    
    
    [HttpGet("advisor/requests/{id:int}", Name = "advisor.requests.show")]
    public async Task<IActionResult> Show(int id)
    {
        var r = await Special(id);
        var me = (AcademicAdvisor)await Me();

        return ViewOf(r.SreqStatus == "With Advisor" ? "Staff/Advisor/Review" : "Staff/Advisor/Decided", new Props
        {
            ["r"] = r,
            ["me"] = me,
            ["record"] = await StaffRequests.RecordAsync(Db, r.Student!),
            ["timeline"] = Timeline.Staff(r, "advisor", me.AdvisorId),
            ["head"] = r.Hod ?? await Db.HeadsOfDepartment.FirstOrDefaultAsync(h => h.DeptId == me.DeptId),
        });
    }

    
    
    [HttpPost("advisor/requests/{id:int}/accept", Name = "advisor.requests.accept")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(DecisionRequest form, int id)
    {
        form.IsReject = false;
        if (!ValidateForm(form)) return BackWithErrors();
        var r = await Special(id);
        try
        {
            await _decisions.AdvisorAccept(r, (AcademicAdvisor)await Me(), (string?)form.Validated("comment"));
        }
        catch (DomainException)
        {
            With("bad", new[] { "This request was already decided.", "Its current status is shown below." });
            return Back();
        }
        await Db.Entry(r).ReloadAsync();                  
        await Db.LoadAsync(r, "Hod", "Student");          

        With("ok", new[] { "Your decision has been signed and saved.",
            r.SreqNumber + " was accepted and is now with " + (r.Hod?.FullName ?? "the head of department") + " for the final decision. "
            + r.Student!.FullName + " has been notified." });
        return RedirectToNamed("advisor.requests.show", new { id });
    }

    
    
    [HttpPost("advisor/requests/{id:int}/reject", Name = "advisor.requests.reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(DecisionRequest form, int id)
    {
        form.IsReject = true;
        if (!ValidateForm(form)) return BackWithErrors();
        var r = await Special(id);
        try
        {
            await _decisions.AdvisorReject(r, (AcademicAdvisor)await Me(), (string)form.Validated("rejection_reason")!);
        }
        catch (DomainException)
        {
            With("bad", new[] { "This request was already decided.", "Its current status is shown below." });
            return Back();
        }

        With("ok", new[] { "Your decision has been signed and saved.",
            r.SreqNumber + " was rejected and closed. " + r.Student!.FullName + " has been notified." });
        return RedirectToNamed("advisor.requests.show", new { id });
    }
}
