
using JicRss.Controllers.StudentArea;
using JicRss.Models;
using JicRss.Models.Concerns;
using JicRss.Support;
using JicRss.Support.Exceptions;
using JicRss.Support.Services;
using JicRss.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.Staff;


[Authorize(Roles = "coordinator")]
public class CoordinatorController : StaffController
{
    private readonly ScheduleService _schedule;

    public CoordinatorController(ScheduleService schedule) { _schedule = schedule; }

    public static readonly IReadOnlyDictionary<string, int> PRIORITY = new Dictionary<string, int> { ["High"] = 0, ["Medium"] = 1, ["Low"] = 2 };

    
    private async Task<List<IsRequest>> OpenWork()
    {
        var deptId = (await Me()).DeptIdValue;
        var normal = await Db.NormalRequests.Where(r => NormalRequest.OPEN.Contains(r.NreqStatus) && r.Student!.DeptId == deptId)
            .Include(r => r.Student).Include(r => r.Course).Include(r => r.RequestedSection).ToListAsync();
        var special = await Db.SpecialRequests.Where(r => r.SreqStatus == "Accepted" && r.Student!.DeptId == deptId)
            .Include(r => r.Student).Include(r => r.Course).ToListAsync();

        
        return normal.Cast<IsRequest>().Concat(special).OrderBy(r => string.Format("{0}-{1:00}-{2}",
            PRIORITY.GetValueOrDefault(r is NormalRequest n ? n.NreqPriority : ((SpecialRequest)r).SreqPriority, 1),
            10 - r.Student!.StudentAcademicLevel,
            StudentRequests.SubmittedDate(r)?.ToString("yyyyMMddHHmmss")), StringComparer.Ordinal).ToList();
    }

    
    
    [HttpGet("coordinator", Name = "coordinator.dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var me = await Me();
        var deptId = me.DeptIdValue;
        var work = await OpenWork();

        
        var from = Clock.Now.StartOfMonth().AddMonths(-5);
        var done = await Db.RequestStatusHistory
            .Where(h => h.HistNewStatus == "Completed" && h.HistChangedByRole == "Scheduling Coordinator" && h.HistChangeDate >= from)
            .Where(h => (h.SpecialRequest != null && h.SpecialRequest.Student!.DeptId == deptId)
                     || (h.NormalRequest != null && h.NormalRequest.Student!.DeptId == deptId))
            .Select(h => h.HistChangeDate).ToListAsync();
        var months = new List<(string Label, int Value)>();
        for (var m = from; m <= Clock.Now; m = m.AddMonths(1))
            months.Add((m.ToString("MMM"), done.Count(d => d.ToString("yyyy-MM") == m.ToString("yyyy-MM"))));

        var @new = work.Count(r => r.Status == "New");
        var process = work.Count(r => r.Status == "Under Process");
        var ready = work.Count(r => r.Status == "Accepted");

        return ViewOf("Staff/Coordinator/Dashboard", new Props
        {
            ["me"] = me,
            ["work"] = work,
            ["months"] = months,
            ["range"] = from.ToString("MMM") + " – " + Clock.Now.ToString("MMM"),
            ["split"] = new List<Props>
            {
                new() { ["value"] = ready, ["color"] = "#148A66", ["label"] = "Ready to apply" },
                new() { ["value"] = process, ["color"] = "#F2C14E", ["label"] = "Under process" },
                new() { ["value"] = @new, ["color"] = "#D92D20", ["label"] = "New" },
            },
            ["kpi"] = new Props
            {
                ["normal"] = @new + process,
                ["ready"] = ready,
                ["done"] = done.Count(d => d >= Config.SemesterStartDate),
                ["waiting"] = await Db.QueueTickets.CountAsync(t => t.Student!.DeptId == deptId && t.TicketStatus == "Waiting"),
            },
        });
    }

    
    
    [HttpGet("coordinator/requests", Name = "coordinator.requests")]
    public async Task<IActionResult> Requests(string? filter, string? q)
    {
        var deptId = (await Me()).DeptIdValue;
        var all = (await Db.NormalRequests.Where(r => r.NreqStatus != "Draft" && r.Student!.DeptId == deptId)
                .Include(r => r.Student).Include(r => r.Course).ToListAsync()).Cast<IsRequest>()
            .Concat(await Db.SpecialRequests.Where(r => (r.SreqStatus == "Accepted" || r.SreqStatus == "Completed") && r.SreqHodDecision == "Accepted"
                    && r.Student!.DeptId == deptId).Include(r => r.Student).Include(r => r.Course).ToListAsync())
            .OrderByDescending(r => StudentRequests.SubmittedDate(r)).ToList();

        var tests = new Dictionary<string, Func<IsRequest, bool>>
        {
            ["all"] = r => true,
            ["normal"] = r => !r.IsSpecial(),
            ["special"] = r => r.IsSpecial(),
            ["open"] = r => new[] { "New", "Under Process", "Accepted" }.Contains(r.Status),
            ["overdue"] = r => StatusBadge.IsOverdue(r),
            ["closed"] = r => new[] { "Completed", "Rejected", "Cancelled" }.Contains(r.Status),
        };
        filter = filter != null && tests.ContainsKey(filter) ? filter : "all";
        q = (q ?? "").Trim();
        var counts = tests.ToDictionary(kv => kv.Key, kv => all.Count(kv.Value));
        var rows = all.Where(tests[filter]).Where(r => q == "" || (r.Number + " " + r.Student!.StudentUniversityId
            + " " + r.Student.FullName + " " + r.Course!.CourseCode).ToLowerInvariant().Contains(q.ToLowerInvariant())).ToList();

        var paginator = Paginator<IsRequest>.Of(rows, PER_PAGE, Request, "filter", "q");

        return ViewOf("Staff/Coordinator/Requests", new Props { ["filter"] = filter, ["q"] = q, ["counts"] = counts, ["paginator"] = paginator });
    }

    
    
    [HttpGet("coordinator/normal/{id:int}", Name = "coordinator.normal.show")]
    public async Task<IActionResult> Normal(int id)
    {
        var r = await NormalOf(id);
        var current = await CurrentSchedule(r.Student!);
        var sections = await SectionChoices(r.CourseId, current);
        var requested = sections.FirstOrDefault(x => x.Get<Section>("s").SectionId == r.RequestedSectionId && x.Get<bool>("open"));
        var fallback = requested ?? sections.FirstOrDefault(x => x.Get<bool>("open") && x.Get<List<string>>("clash").Count == 0);

        return ViewOf("Staff/Coordinator/Normal", new Props
        {
            ["r"] = r,
            ["record"] = await StaffRequests.RecordAsync(Db, r.Student!),
            ["sections"] = sections,
            ["chosen"] = TempData.Old("section_id", fallback?.Get<Section>("s").SectionId.ToString()),   
            ["current"] = current,
            ["credits"] = current.Sum(e => e.Section!.Course!.CourseCreditHours),
        });
    }

    
    
    [HttpPost("coordinator/normal/{id:int}", Name = "coordinator.normal.store")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NormalStore(ApplyRequest form, int id)
    {
        if (!ValidateForm(form)) return BackWithErrors();
        var r = await NormalOf(id);
        AbortUnless(NormalRequest.OPEN.Contains(r.NreqStatus), 404);
        var comment = (string?)form.Validated("coordinator_comment");

        if ((string?)form.Validated("action") == "save")
        {
            await _schedule.SaveDraft(r, (SchedulingCoordinator)await Me(), comment);

            With("ok", new[] { r.NreqNumber + " is under process.", r.Student!.FullName + " has been notified." });
            return RedirectToNamed("coordinator.normal.show", new { id });
        }
        var sectionId = (int?)form.Validated("section_id");
        var section = await Db.Sections.FirstOrDefaultAsync(s => s.SectionId == sectionId && s.CourseId == r.CourseId);
        if (section == null)
            return BackWithErrors(new Dictionary<string, string[]> { ["section_id"] = new[] { "Choose a section of " + r.Course!.CourseCode } });
        try
        {
            await _schedule.Apply(r, section, (SchedulingCoordinator)await Me(), comment);
        }
        catch (DomainException e)
        {
            return BackWithErrors(new Dictionary<string, string[]> { ["section_id"] = new[] { e.Message } });
        }

        With("ok", new[] { r.NreqNumber + " has been completed.",
            r.Student!.FullName + " is now registered in " + r.Course!.CourseCode + " section " + section.SectionNumber + " and has been notified." });
        return RedirectToNamed("coordinator.normal.show", new { id });
    }

    
    
    [HttpPost("coordinator/normal/{id:int}/reject", Name = "coordinator.normal.reject")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NormalReject(DecisionRequest form, int id)
    {
        form.IsReject = true;
        form.IsCoordinatorRoute = true;   
        if (!ValidateForm(form)) return BackWithErrors();
        var r = await NormalOf(id);
        try
        {
            await _schedule.Reject(r, (SchedulingCoordinator)await Me(), (string)form.Validated("rejection_reason")!);
        }
        catch (DomainException)
        {
            With("bad", new[] { "This request was already closed.", "Its current status is shown below." });
            return Back();
        }

        With("ok", new[] { r.NreqNumber + " was rejected and closed.", r.Student!.FullName + " has been notified." });
        return RedirectToNamed("coordinator.normal.show", new { id });
    }

    
    
    [HttpGet("coordinator/queue", Name = "coordinator.queue")]
    public async Task<IActionResult> Queue()
    {
        var deptId = (await Me()).DeptIdValue;
        IQueryable<QueueTicket> Base() => Db.QueueTickets.Where(t => t.Student!.DeptId == deptId).Include(t => t.Student).Include(t => t.Coordinator);
        var live = await Base().Where(t => QueueTicket.LIVE.Contains(t.TicketStatus))
            .OrderBy(t => t.TicketStatus == "Called" ? 0 : 1)   
            .ThenBy(t => t.TicketJoinTime).ToListAsync();
        var today = Clock.Today;
        var todays = await Base().Where(t => !QueueTicket.LIVE.Contains(t.TicketStatus) && t.TicketJoinTime >= today && t.TicketJoinTime < today.AddDays(1))   
            .OrderByDescending(t => t.TicketEndTime).ToListAsync();
        var avg = await AverageServiceMinutes(Base(), Config.SemesterStartDate);

        return ViewOf("Staff/Coordinator/Queue", new Props
        {
            ["live"] = live,
            ["today"] = todays,
            ["kpi"] = new Props
            {
                ["waiting"] = live.Count(t => t.TicketStatus == "Waiting"),
                ["called"] = live.Count(t => t.TicketStatus == "Called"),
                ["served"] = todays.Count(t => t.TicketStatus == "Served"),
                ["avg"] = avg == null ? (int?)null : Math.Max(1, (int)Math.Round(avg.Value, MidpointRounding.AwayFromZero)),
            },
        });
    }

    
    [HttpPost("coordinator/queue/next", Name = "coordinator.queue.next")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CallNext([FromServices] QueueService queue)
    {
        var ticket = await queue.CallNext((SchedulingCoordinator)await Me());
        if (ticket != null)
        {
            await Db.LoadAsync(ticket, "Student");
            With("ok", new[] { "Ticket " + ticket.TicketNumber + " called.", ticket.Student!.FullName + " is asked to come to your desk." });
        }
        else
        {
            With("bad", new[] { "Nobody is waiting.", "New tickets appear here automatically." });
        }

        return RedirectToNamed("coordinator.queue");
    }

    
    [HttpPost("coordinator/queue/{id:int}/close", Name = "coordinator.queue.close")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseTicket([FromServices] QueueService queue, int id, string? outcome)
    {
        var ticket = await Db.QueueTickets.FindAsync(id) ?? throw Abort(404);   
        outcome = outcome == "No Show" ? "No Show" : "Served";
        try
        {
            await queue.Close(ticket, (SchedulingCoordinator)await Me(), outcome);
        }
        catch (DomainException)
        {
            With("bad", new[] { "Ticket " + ticket.TicketNumber + " is no longer in the queue.", "" });
            return RedirectToNamed("coordinator.queue");
        }

        With("ok", new[] { "Ticket " + ticket.TicketNumber + " — " + outcome.ToLowerInvariant() + ".", "" });
        return RedirectToNamed("coordinator.queue");
    }

    
    
    [HttpGet("coordinator/schedules", Name = "coordinator.schedules")]
    public async Task<IActionResult> Schedules(string? q, int? student, int page = 1)
    {
        var deptId = (await Me()).DeptIdValue;
        q = (q ?? "").Trim();
        var students = Db.Students.Where(s => s.DeptId == deptId);
        if (q != "")
            students = students.Where(s => s.StudentUniversityId.Contains(q) || s.StudentFname.Contains(q) || s.StudentLname.Contains(q));
        students = students.OrderBy(s => s.StudentFname);
        Student? one = student.HasValue
            ? await Db.Students.FirstOrDefaultAsync(s => s.DeptId == deptId && s.StudentId == student) ?? throw Abort(404)
            : (q != "" && await students.CountAsync() == 1 ? await students.FirstAsync() : null);

        if (one != null)
            return ViewOf("Staff/Coordinator/Schedule", (await ScheduleController.Data(Db, Config, one)).Plus(new Props { ["q"] = q }));

        var rows = await students.PaginateAsync(PER_PAGE, page, Request);
        
        var ids = rows.Items.Select(s => s.StudentId).ToList();
        var courses = await Db.Enrollments.Where(e => ids.Contains(e.StudentId) && e.EnrollStatus == "Registered" && e.EnrollSemester == Config.Semester)
            .GroupBy(e => e.StudentId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);

        return ViewOf("Staff/Coordinator/Schedules", new Props { ["rows"] = rows, ["courses"] = courses, ["q"] = q });
    }

    
    
    [HttpGet("coordinator/schedules/{id:int}/print", Name = "coordinator.schedules.print")]
    public async Task<IActionResult> SchedulePrint(int id)
    {
        var deptId = (await Me()).DeptIdValue;
        var student = await Db.Students.Include(s => s.Department).FirstOrDefaultAsync(s => s.DeptId == deptId && s.StudentId == id) ?? throw Abort(404);

        return ViewOf("Print/Schedule", await ScheduleController.Data(Db, Config, student));
    }

    private async Task<NormalRequest> NormalOf(int id)
    {
        var deptId = (await Me()).DeptIdValue;

        return await Db.NormalRequests.Where(r => r.NreqId == id && r.NreqStatus != "Draft" && r.Student!.DeptId == deptId)
            .Include(r => r.Student!).ThenInclude(s => s.Department)
            .Include(r => r.Course).Include(r => r.CurrentSection).Include(r => r.RequestedSection).Include(r => r.Coordinator).Include(r => r.History)
            .FirstOrDefaultAsync() ?? throw Abort(404);
    }

    
    
    [HttpGet("coordinator/accepted", Name = "coordinator.accepted")]
    public async Task<IActionResult> Accepted()
    {
        var me = await Me();
        var deptId = me.DeptIdValue;
        var start = Config.SemesterStartDate;

        var rows = await Db.SpecialRequests.Where(r => r.SreqStatus == "Accepted" && r.Student!.DeptId == deptId)
            .Include(r => r.Student).Include(r => r.Course).OrderBy(r => r.SreqHodDecisionDate).ToListAsync();

        
        var applied = await Db.RequestStatusHistory
            .Where(h => h.HistNewStatus == "Completed" && h.HistChangedByRole == "Scheduling Coordinator" && h.HistChangeDate >= start)
            .CountAsync(h => (h.SpecialRequest != null && h.SpecialRequest.Student!.DeptId == deptId)
                          || (h.NormalRequest != null && h.NormalRequest.Student!.DeptId == deptId));

        var queue = Db.QueueTickets.Where(t => t.Student!.DeptId == deptId);
        var avg = await AverageServiceMinutes(queue, start);

        return ViewOf("Staff/Coordinator/Accepted", new Props
        {
            ["rows"] = rows,
            ["applied"] = applied,
            ["waiting"] = await queue.CountAsync(t => t.TicketStatus == "Waiting"),
            ["avg"] = avg == null ? (int?)null : Math.Max(1, (int)Math.Round(avg.Value, MidpointRounding.AwayFromZero)),
        });
    }

    
    [HttpGet("coordinator/accepted/export", Name = "coordinator.accepted.export")]
    public async Task<IActionResult> Export()
    {
        var me = await Me();
        var rows = await Db.SpecialRequests.Where(r => r.SreqStatus == "Accepted" && r.Student!.DeptId == me.DeptIdValue)
            .Include(r => r.Student).Include(r => r.Course).Include(r => r.Documents).OrderBy(r => r.SreqHodDecisionDate).ToListAsync();

        return StaffRequests.Csv(rows, "coordinator");
    }

    
    
    [HttpGet("coordinator/special/{id:int}/apply", Name = "coordinator.special.apply")]
    public async Task<IActionResult> Apply(int id)
    {
        var r = await Special(id);
        AbortUnless(new[] { "Accepted", "Completed" }.Contains(r.SreqStatus), 404);   
        var student = r.Student!;
        var current = await CurrentSchedule(student);
        var sections = await SectionChoices(r.CourseId, current);
        var first = sections.FirstOrDefault(x => x.Get<bool>("open") && x.Get<List<string>>("clash").Count == 0);

        return ViewOf("Staff/Coordinator/Apply", new Props
        {
            ["r"] = r,
            ["record"] = await StaffRequests.RecordAsync(Db, student),
            ["sections"] = sections,
            ["chosen"] = TempData.Old("section_id", first?.Get<Section>("s").SectionId.ToString()),   
            ["current"] = current,
            ["credits"] = current.Sum(e => e.Section!.Course!.CourseCreditHours),
        });
    }

    
    
    [HttpPost("coordinator/special/{id:int}/apply", Name = "coordinator.special.store")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Store(ApplyRequest form, int id)
    {
        if (!ValidateForm(form)) return BackWithErrors();
        var r = await Special(id);
        AbortUnless(r.SreqStatus == "Accepted", 404);
        var comment = (string?)form.Validated("coordinator_comment");

        if ((string?)form.Validated("action") == "save")
        {
            await _schedule.SaveDraft(r, (SchedulingCoordinator)await Me(), comment);

            With("ok", new[] { "Note saved.", r.SreqNumber + " is still waiting to be applied." });
            return RedirectToNamed("coordinator.special.apply", new { id });
        }

        var sectionId = (int?)form.Validated("section_id");
        var section = await Db.Sections.FirstOrDefaultAsync(s => s.SectionId == sectionId && s.CourseId == r.CourseId);
        if (section == null)
            return BackWithErrors(new Dictionary<string, string[]> { ["section_id"] = new[] { "Choose a section of " + r.Course!.CourseCode } });
        try
        {
            await _schedule.Apply(r, section, (SchedulingCoordinator)await Me(), comment);
        }
        catch (DomainException e)
        {
            return BackWithErrors(new Dictionary<string, string[]> { ["section_id"] = new[] { e.Message } });
        }

        With("ok", new[] { r.SreqNumber + " has been applied and completed.",
            r.Student!.FullName + " is now registered in " + r.Course!.CourseCode + " section " + section.SectionNumber + " and has been notified." });
        return RedirectToNamed("coordinator.accepted");
    }

    
    private async Task<List<Enrollment>> CurrentSchedule(Student student)
        => (await Db.Enrollments.Where(e => e.StudentId == student.StudentId && e.EnrollStatus == "Registered" && e.EnrollSemester == Config.Semester)
            .Include(e => e.Section!).ThenInclude(s => s.Course).ToListAsync())
            .OrderBy(e => e.Section!.Course!.CourseCode, StringComparer.Ordinal).ToList();

    
    private async Task<List<Props>> SectionChoices(int courseId, List<Enrollment> current)
        => (await Db.Sections.Where(s => s.CourseId == courseId && s.SectionSemester == Config.Semester).OrderBy(s => s.SectionNumber).ToListAsync())
            .Select(s => new Props
            {
                ["s"] = s, ["clash"] = Clashes(s, current), ["free"] = s.SeatsFree,
                ["open"] = s.SectionStatus == "Open" && s.SeatsFree > 0,
            }).ToList();

    
    private static List<string> Clashes(Section s, List<Enrollment> current)
    {
        static string[] Days(string str) => str.Split('/').Select(x => x.Trim()).ToArray();
        var output = new List<string>();
        foreach (var e in current)
        {
            var o = e.Section!;
            if (o.CourseId == s.CourseId)
                continue;
            var sameDay = Days(s.SectionDays).Intersect(Days(o.SectionDays)).ToList();
            if (sameDay.Count > 0 && s.SectionStartTime < o.SectionEndTime && o.SectionStartTime < s.SectionEndTime)
                output.Add(o.Course!.CourseCode + " (" + string.Join("/", sameDay) + " " + o.TimeRange + ")");
        }

        return output;
    }

    
    private static async Task<double?> AverageServiceMinutes(IQueryable<QueueTicket> query, DateTime since)
    {
        var seconds = await query.Where(t => t.TicketStatus == "Served" && t.TicketCallTime != null && t.TicketJoinTime >= since)
            .AverageAsync(t => (double?)EF.Functions.DateDiffSecond(t.TicketCallTime!.Value, t.TicketEndTime!.Value));

        return seconds.HasValue ? seconds.Value / 60.0 : null;
    }
}
