
using JicRss.Support;
using JicRss.Support.Services;

namespace JicRss.Controllers.StudentArea;


public class DashboardController : StudentController
{
    private readonly RequestService _requests;

    public DashboardController(RequestService requests) { _requests = requests; }

    
    [HttpGet("student", Name = "student.dashboard")]
    public async Task<IActionResult> Invoke()
    {
        var student = await StudentAsync();
        await Db.LoadAsync(student, "Department");   
        var all = await StudentRequests.AllAsync(Db, student);
        var start = Config.SemesterStartDate;

        
        var sent = all.Where(r => r.Status != "Draft" && StudentRequests.SubmittedDate(r) >= start).ToList();
        var accepted = sent.Count(r => new[] { "Accepted", "Completed" }.Contains(r.Status));
        var open = sent.Count(r => new[] { "With Advisor", "With Head of Department", "New", "Under Process" }.Contains(r.Status));
        var rejected = sent.Count(r => r.Status == "Rejected");

        
        var months = Enumerable.Range(0, 4).Select(i => 3 - i).Select(i => Clock.Now.StartOfMonth().AddMonths(-i)).ToList();   
        var bars = months.Select(m => new Props
        {
            ["label"] = m.ToString("MMM"),
            ["value"] = all.Count(r => r.Status != "Draft" && StudentRequests.SubmittedDate(r)?.ToString("yyyy-MM") == m.ToString("yyyy-MM")),
            ["month"] = m.ToString("MMMM"),
        }).ToList();
        var busiest = bars.OrderByDescending(b => b.Get<int>("value")).First();

        var completed = (int)(student.StudentCompletedHours ?? 0);
        var plan = Config.PlanHours;
        var left = Math.Max(0, plan - completed);

        var day = Config.Registration.Days.FirstOrDefault(d => completed >= d.MinHours);

        return ViewOf("Student/Dashboard", new Props
        {
            ["student"] = student,
            ["kpi"] = new Props { ["sent"] = sent.Count, ["open"] = open, ["applied"] = sent.Count(r => r.Status == "Completed"), ["rejected"] = rejected },
            ["donut"] = new List<Props>
            {
                new() { ["value"] = accepted, ["color"] = "#148A66", ["label"] = "Accepted" },
                new() { ["value"] = open, ["color"] = "#F2C14E", ["label"] = "Open" },
                new() { ["value"] = rejected, ["color"] = "#D92D20", ["label"] = "Rejected" },
            },
            ["bars"] = bars,
            ["busiest"] = busiest.Get<int>("value") > 0 ? busiest.Get<string>("month") : null,
            ["range"] = months.First().ToString("MMM") + " – " + months.Last().ToString("MMM yyyy"),
            ["completed"] = completed,
            ["left"] = left,
            ["semesters"] = left == 0 ? 0 : (int)Math.Ceiling(left / 18.0),   
            ["recent"] = all.Where(r => r.Status != "Draft").Take(4).ToList(),
            ["regDay"] = day?.Label,
            ["regCloses"] = DateTime.Parse(Config.Registration.Closes, System.Globalization.CultureInfo.InvariantCulture),
            ["advisor"] = await _requests.AdvisorFor(student),
        });
    }
}
