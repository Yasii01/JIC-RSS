
using System.Text;
using JicRss.Controllers.Staff;
using JicRss.Models;
using JicRss.Support;
using JicRss.Support.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Users = JicRss.Controllers.Admin.UserController;

namespace JicRss.Controllers.Admin;





[Authorize(Roles = "admin")]
public class AdminController : Controller
{
    
    public static readonly IReadOnlyList<KeyValuePair<string, string[]>> PERMISSIONS = new List<KeyValuePair<string, string[]>>
    {
        new("Send normal and special requests, upload documents", new[] { "student" }),
        new("Cancel own request while waiting", new[] { "student" }),
        new("Join the virtual queue", new[] { "student" }),
        new("Review special requests of the department", new[] { "advisor", "hod" }),
        new("Accept / reject with digital signature", new[] { "advisor", "hod" }),
        new("Final decision after the advisor", new[] { "hod" }),
        new("Department dashboard and reports", new[] { "hod", "coordinator", "admin" }),
        new("Process normal requests, update schedules", new[] { "coordinator" }),
        new("Apply accepted special requests", new[] { "coordinator" }),
        new("Manage the virtual queue", new[] { "coordinator" }),
        new("Manage user accounts", new[] { "admin" }),
        new("Manage departments and courses", new[] { "admin" }),
        new("System-wide reports and activity log", new[] { "admin" }),
    };

    private readonly ReportService _reports;

    public AdminController(ReportService reports) { _reports = reports; }

    
    [HttpGet("admin", Name = "admin.dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var start = Config.SemesterStartDate.StartOfDay();
        var special = _reports.Summary(await _reports.SpecialRequests(start, Clock.Now.EndOfDay()));

        var accounts = new List<Props>();
        foreach (var (key, r) in Users.ROLES)
            accounts.Add(new Props { ["label"] = r.Label, ["key"] = key, ["active"] = await r.CountActive(Db), ["total"] = await r.Count(Db) });

        var departments = await Db.Departments.OrderBy(d => d.DeptName).ToListAsync();
        foreach (var d in departments) d.StudentsCount = await Db.Students.CountAsync(s => s.DeptId == d.DeptId);   

        return ViewOf("Admin/Dashboard", new Props
        {
            ["accounts"] = accounts,
            ["received"] = await Db.RequestStatusHistory.CountAsync(h => h.HistOldStatus == null && h.HistChangeDate >= start),
            ["open"] = await Db.NormalRequests.CountAsync(r => NormalRequest.OPEN.Contains(r.NreqStatus))
                     + await Db.SpecialRequests.CountAsync(r => SpecialRequest.OPEN.Contains(r.SreqStatus)),
            ["avgDays"] = special.AvgDays,
            ["latest"] = await Db.RequestStatusHistory.Include(h => h.NormalRequest).Include(h => h.SpecialRequest)
                .OrderByDescending(h => h.HistChangeDate).ThenByDescending(h => h.HistId).Take(8).ToListAsync(),
            ["departments"] = departments,
        });
    }

    
    [HttpGet("admin/roles", Name = "admin.roles")]
    public async Task<IActionResult> Roles()
    {
        var accounts = new List<Props>();
        foreach (var r in Users.ROLES.Values)
            accounts.Add(new Props { ["label"] = r.Label, ["active"] = await r.CountActive(Db), ["total"] = await r.Count(Db) });

        return ViewOf("Admin/Roles", new Props { ["permissions"] = PERMISSIONS, ["accounts"] = accounts });
    }

    
    
    [HttpGet("admin/reports", Name = "admin.reports")]
    public async Task<IActionResult> Reports(string? period, string? @case, int? dept, string? status)
        => ViewOf("Admin/Reports", await ReportData(period, @case, dept, status));

    
    
    [HttpGet("admin/reports/print", Name = "admin.reports.print")]
    public async Task<IActionResult> PrintReport(string? period, string? @case, int? dept, string? status)
    {
        var d = await ReportData(period, @case, dept, status);
        var deptModel = d.Get<Department?>("dept");

        return ViewOf("Print/Report", d.Plus(new Props
        {
            ["scopeTitle"] = "System report — " + (deptModel?.DeptName ?? "all departments"),
            ["scopeCode"] = deptModel?.DeptCode ?? "ALL",
            ["extra"] = null,
        }));
    }

    
    [HttpGet("admin/reports/export", Name = "admin.reports.export")]
    public async Task<IActionResult> ExportReport(string? period, string? @case, int? dept, string? status)
    {
        var d = await ReportData(period, @case, dept, status);
        var sum = d.Get<ReportService.SummaryRow>("sum");
        var sb = new StringBuilder();
        Csv.PutRow(sb, new object?[] { "System report", d.Get<Department?>("dept")?.DeptName ?? "All departments", d.Get<string>("periodLabel") });
        Csv.PutRow(sb, new object?[] { "Case type", "Received", "Accepted", "Rejected", "Still open", "Average decision time (days)" });
        foreach (var row in d.Get<List<ReportService.SummaryRow>>("byCase"))
            Csv.PutRow(sb, new object?[] { row.CaseType, row.Received, row.Accepted, row.Rejected, row.Open, row.AvgDays });
        Csv.PutRow(sb, new object?[] { "Total", sum.Received, sum.Accepted, sum.Rejected, sum.Open, sum.AvgDays });

        return Csv.Download(sb, "system-report-" + Clock.Now.ToString("yyyy-MM-dd") + ".csv");
    }

    
    
    [HttpGet("admin/activity", Name = "admin.activity")]
    public async Task<IActionResult> Activity(string? type, string? role, string? q, int page = 1)
    {
        type = type is "Special" or "Normal" ? type : null;
        role = role != null && RequestStatusHistory.ROLES.Contains(role) ? role : null;
        q = (q ?? "").Trim();

        var query = Db.RequestStatusHistory
            .Include(h => h.NormalRequest).ThenInclude(n => n!.Student)
            .Include(h => h.SpecialRequest).ThenInclude(s => s!.Student)
            .AsQueryable();
        if (type != null) query = query.Where(h => h.HistRequestType == type);
        if (role != null) query = query.Where(h => h.HistChangedByRole == role);
        if (q != "")
            query = query.Where(h => (h.NormalRequest != null && h.NormalRequest.NreqNumber.Contains(q))
                || (h.SpecialRequest != null && h.SpecialRequest.SreqNumber.Contains(q)));
        var rows = await query.OrderByDescending(h => h.HistChangeDate).ThenByDescending(h => h.HistId).PaginateAsync(20, page, Request);

        return ViewOf("Admin/Activity", new Props
        {
            ["rows"] = rows, ["type"] = type, ["role"] = role, ["q"] = q,
            ["counts"] = new Dictionary<string, int>
            {
                ["all"] = await Db.RequestStatusHistory.CountAsync(),
                ["Special"] = await Db.RequestStatusHistory.CountAsync(h => h.HistRequestType == "Special"),
                ["Normal"] = await Db.RequestStatusHistory.CountAsync(h => h.HistRequestType == "Normal"),
            },
        });
    }

    private async Task<Props> ReportData(string? periodQ, string? caseQ, int? deptQ, string? statusQ)
    {
        var period = periodQ != null && HodController.PERIODS.ContainsKey(periodQ) ? periodQ : "6m";
        var @case = caseQ != null && SpecialRequest.CASE_TYPES.Contains(caseQ) ? caseQ : null;
        var departments = await Db.Departments.OrderBy(d => d.DeptName).ToListAsync();
        var dept = departments.FirstOrDefault(d => d.DeptId == (deptQ ?? 0));
        var status = statusQ != null && HodController.STATUSES.ContainsKey(statusQ) ? statusQ : null;

        var to = Clock.Now.EndOfDay();
        var from = period switch
        {
            "semester" => Config.SemesterStartDate.StartOfDay(),
            "30d" => Clock.Now.AddDays(-30).StartOfDay(),
            _ => Clock.Now.StartOfMonth().AddMonths(-5),
        };
        var rows = await _reports.SpecialRequests(from, to, new ReportService.Filters(dept?.DeptId, @case, null, status));
        var sum = _reports.Summary(rows);
        var split = sum.Accepted + sum.Rejected + sum.Open;
        int Pct(int n) => split != 0 ? (int)Math.Round(n * 100.0 / split, MidpointRounding.AwayFromZero) : 0;
        var range = from.ToString("MMM") + " – " + to.ToString("MMM");

        return new Props
        {
            ["departments"] = departments, ["dept"] = dept, ["period"] = period, ["case"] = @case, ["status"] = status,
            ["active"] = new object?[] { period != "6m", @case, dept, status }.Count(v => v is true || (v is not null and not bool)),   
            ["periodLabel"] = range + " " + to.ToString("yyyy"), ["range"] = range,
            ["sum"] = sum, ["months"] = _reports.PerMonth(rows, from, to), ["byCase"] = _reports.ByCaseType(rows),
            ["split"] = new List<Props>
            {
                new() { ["value"] = sum.Accepted, ["color"] = "#148A66", ["label"] = "Accepted", ["pct"] = Pct(sum.Accepted) },
                new() { ["value"] = sum.Rejected, ["color"] = "#D92D20", ["label"] = "Rejected", ["pct"] = Pct(sum.Rejected) },
                new() { ["value"] = sum.Open, ["color"] = "#F2C14E", ["label"] = "Pending", ["pct"] = Pct(sum.Open) },
            },
        };
    }
}
