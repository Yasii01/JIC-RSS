
using System.Text;
using JicRss.Models;
using JicRss.Support;
using JicRss.Support.Exceptions;
using JicRss.Support.Services;
using JicRss.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.Staff;


[Authorize(Roles = "hod")]
public class HodController : StaffController
{
    public static readonly IReadOnlyDictionary<string, string> PERIODS = new Dictionary<string, string>
    {
        ["6m"] = "Last 6 months", ["semester"] = "This semester", ["30d"] = "Last 30 days",
    };
    public static readonly IReadOnlyDictionary<string, string> STATUSES = new Dictionary<string, string>
    {
        ["accepted"] = "Accepted", ["rejected"] = "Rejected", ["open"] = "Still open",
    };

    private readonly DecisionService _decisions;
    private readonly ReportService _reports;

    public HodController(DecisionService decisions, ReportService reports) { _decisions = decisions; _reports = reports; }

    
    
    [HttpGet("hod", Name = "hod.dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var me = (HeadOfDepartment)await Me();
        await Db.LoadAsync(me, "Department");
        var rows = await _reports.SpecialRequests(Config.SemesterStartDate.StartOfDay(), Clock.Now.EndOfDay(), new ReportService.Filters(DeptId: me.DeptId));

        return ViewOf("Staff/Hod/Dashboard", new Props
        {
            ["me"] = me,
            ["sum"] = _reports.Summary(rows),
            ["waiting"] = await StaffRequests.Query(Db, "hod", me.DeptId).Where(r => r.SreqStatus == "With Head of Department")
                .OrderBy(r => r.SreqAdvisorDecisionDate).ToListAsync(),   
        });
    }

    
    
    [HttpGet("hod/decisions", Name = "hod.decisions")]
    public async Task<IActionResult> Decisions(string? filter, string? q)
        => ViewOf("Staff/Decisions", (await Decided("hod", filter, q)).Plus(new Props { ["base"] = "hod" }));

    
    
    [HttpGet("hod/requests", Name = "hod.requests.index")]
    public async Task<IActionResult> Index(string? filter, string? q)
        => ViewOf("Staff/Requests/Index", (await Listing("hod", filter, q)).Plus(new Props
        {
            ["crumb"] = "Requests",
            ["heading"] = "Requests accepted by the advisors",
            ["base"] = "hod.requests",
        }));

    
    [HttpGet("hod/requests/export", Name = "hod.requests.export")]
    public async Task<IActionResult> Export(string? filter, string? q)
        => StaffRequests.Csv((await Listing("hod", filter, q)).Get<List<SpecialRequest>>("rows"), "hod");

    
    
    [HttpGet("hod/requests/{id:int}", Name = "hod.requests.show")]
    public async Task<IActionResult> Show(int id, [FromServices] RequestService requests)
    {
        var r = await Special(id);
        AbortUnless(r.SreqAdvisorDecision == "Accepted", 404);   
        var me = (HeadOfDepartment)await Me();

        return ViewOf(r.SreqStatus == "With Head of Department" ? "Staff/Hod/Review" : "Staff/Hod/Decided", new Props
        {
            ["r"] = r,
            ["me"] = me,
            ["record"] = await StaffRequests.RecordAsync(Db, r.Student!),
            ["timeline"] = Timeline.Staff(r, "hod", me.HodId),
            ["coordinator"] = r.Coordinator ?? await requests.CoordinatorFor(r.Student!),
            ["next"] = await StaffRequests.Query(Db, "hod", me.DeptId).Where(x => x.SreqStatus == "With Head of Department")
                .Where(x => x.SreqId != id).OrderBy(x => x.SreqAdvisorDecisionDate).Select(x => (int?)x.SreqId).FirstOrDefaultAsync(),   
        });
    }

    
    
    [HttpPost("hod/requests/{id:int}/accept", Name = "hod.requests.accept")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(DecisionRequest form, int id)
    {
        form.IsReject = false;
        if (!ValidateForm(form)) return BackWithErrors();
        var r = await Special(id);
        try
        {
            await _decisions.HodAccept(r, (HeadOfDepartment)await Me(), (string?)form.Validated("comment"));
        }
        catch (DomainException)
        {
            With("bad", new[] { "This request was already decided.", "Its current status is shown below." });
            return Back();
        }

        With("decided", true);
        return RedirectToNamed("hod.requests.show", new { id });
    }

    
    
    [HttpPost("hod/requests/{id:int}/reject", Name = "hod.requests.reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(DecisionRequest form, int id)
    {
        form.IsReject = true;
        if (!ValidateForm(form)) return BackWithErrors();
        var r = await Special(id);
        try
        {
            await _decisions.HodReject(r, (HeadOfDepartment)await Me(), (string)form.Validated("rejection_reason")!);
        }
        catch (DomainException)
        {
            With("bad", new[] { "This request was already decided.", "Its current status is shown below." });
            return Back();
        }

        With("decided", true);
        return RedirectToNamed("hod.requests.show", new { id });
    }

    
    
    [HttpGet("hod/reports", Name = "hod.reports")]
    public async Task<IActionResult> Reports(string? period, string? @case, int? advisor, string? status)
        => ViewOf("Staff/Hod/Reports", await ReportData(period, @case, advisor, status));

    
    
    [HttpGet("hod/reports/print", Name = "hod.reports.print")]
    public async Task<IActionResult> PrintReport(string? period, string? @case, int? advisor, string? status)
    {
        var d = await ReportData(period, @case, advisor, status);
        var me = d.Get<HeadOfDepartment>("me");
        var adv = d.Get<AcademicAdvisor?>("advisor");

        return ViewOf("Print/Report", d.Plus(new Props
        {
            ["scopeTitle"] = "Department report — " + me.Department!.DeptName,
            ["scopeCode"] = me.Department.DeptCode,
            ["extra"] = adv != null ? "advisor " + adv.FullName : null,
        }));
    }

    
    
    [HttpGet("hod/reports/export", Name = "hod.reports.export")]
    public async Task<IActionResult> ExportReport(string? period, string? @case, int? advisor, string? status)
    {
        var d = await ReportData(period, @case, advisor, status);
        var sum = d.Get<ReportService.SummaryRow>("sum");
        var sb = new StringBuilder();
        Csv.PutRow(sb, new object?[] { "Department performance", d.Get<HeadOfDepartment>("me").Department!.DeptName, d.Get<string>("periodLabel") });
        Csv.PutRow(sb, new object?[] { "Case type", "Received", "Accepted", "Rejected", "Still open", "Average decision time (days)" });
        foreach (var row in d.Get<List<ReportService.SummaryRow>>("byCase"))
            Csv.PutRow(sb, new object?[] { row.CaseType, row.Received, row.Accepted, row.Rejected, row.Open, row.AvgDays });
        Csv.PutRow(sb, new object?[] { "Total", sum.Received, sum.Accepted, sum.Rejected, sum.Open, sum.AvgDays });

        return Csv.Download(sb, "department-report-" + Clock.Now.ToString("yyyy-MM-dd") + ".csv");
    }

    private async Task<Props> ReportData(string? periodQ, string? caseQ, int? advisorQ, string? statusQ)
    {
        var me = (HeadOfDepartment)await Me();
        await Db.LoadAsync(me, "Department");
        var period = periodQ != null && PERIODS.ContainsKey(periodQ) ? periodQ : "6m";
        var @case = caseQ != null && SpecialRequest.CASE_TYPES.Contains(caseQ) ? caseQ : null;
        var advisors = await Db.AcademicAdvisors.Where(a => a.DeptId == me.DeptId).OrderBy(a => a.AdvisorFname).ToListAsync();
        var advisor = advisors.FirstOrDefault(a => a.AdvisorId == (advisorQ ?? 0));
        var status = statusQ != null && STATUSES.ContainsKey(statusQ) ? statusQ : null;

        var to = Clock.Now.EndOfDay();
        var from = period switch
        {
            "semester" => Config.SemesterStartDate.StartOfDay(),
            "30d" => Clock.Now.AddDays(-30).StartOfDay(),
            _ => Clock.Now.StartOfMonth().AddMonths(-5),
        };

        var rows = await _reports.SpecialRequests(from, to, new ReportService.Filters(me.DeptId, @case, advisor?.AdvisorId, status));
        var sum = _reports.Summary(rows);
        var months = _reports.PerMonth(rows, from, to);
        var split = sum.Accepted + sum.Rejected + sum.Open;
        int Pct(int n) => split != 0 ? (int)Math.Round(n * 100.0 / split, MidpointRounding.AwayFromZero) : 0;
        var range = from.ToString("MMM") + " – " + to.ToString("MMM");

        return new Props
        {
            ["me"] = me, ["advisors"] = advisors,
            ["period"] = period, ["case"] = @case, ["advisor"] = advisor, ["status"] = status,
            ["active"] = (period != "6m" ? 1 : 0) + (@case != null ? 1 : 0) + (advisor != null ? 1 : 0) + (status != null ? 1 : 0),   
            ["periodLabel"] = range + " " + to.ToString("yyyy"), ["range"] = range,
            ["sum"] = sum, ["months"] = months, ["byCase"] = _reports.ByCaseType(rows),
            ["split"] = new List<Props>
            {
                new() { ["value"] = sum.Accepted, ["color"] = "#148A66", ["label"] = "Accepted", ["pct"] = Pct(sum.Accepted) },
                new() { ["value"] = sum.Rejected, ["color"] = "#D92D20", ["label"] = "Rejected", ["pct"] = Pct(sum.Rejected) },
                new() { ["value"] = sum.Open, ["color"] = "#F2C14E", ["label"] = "Pending", ["pct"] = Pct(sum.Open) },
            },
        };
    }
}
