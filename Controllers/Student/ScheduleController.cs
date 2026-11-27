
using JicRss.Data;
using JicRss.Models;
using JicRss.Support;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.StudentArea;


public class ScheduleController : StudentController
{
    
    [HttpGet("student/schedule", Name = "student.schedule")]
    public async Task<IActionResult> Invoke()
    {
        var student = await StudentAsync();

        return ViewOf("Student/Schedule", await Data(Db, Config, student));
    }

    
    
    [HttpGet("student/schedule/print", Name = "student.schedule.print")]
    public async Task<IActionResult> Print()
    {
        var student = await StudentAsync();
        await Db.LoadAsync(student, "Department");

        return ViewOf("Print/Schedule", await Data(Db, Config, student));
    }

    
    public static async Task<Props> Data(AppDbContext db, JicRssOptions config, Student student)
    {
        var semester = config.Semester;
        var enrollments = (await db.Enrollments.Where(e => e.StudentId == student.StudentId && e.EnrollStatus == "Registered")
            .Where(e => e.EnrollSemester == semester)
            .Include(e => e.Section!).ThenInclude(s => s.Course).Include(e => e.Coordinator).ToListAsync())
            .OrderByDescending(e => e.EnrollRegisteredDate).ToList();

        var special = await db.SpecialRequests.Where(r => r.StudentId == student.StudentId).Include(r => r.Course).Include(r => r.Coordinator).ToListAsync();
        var normal = await db.NormalRequests.Where(r => r.StudentId == student.StudentId).Include(r => r.Course).Include(r => r.Coordinator).ToListAsync();

        
        
        object? Behind(Enrollment e) =>
            (object?)special.FirstOrDefault(r => r.Status == "Completed" && r.CourseId == e.Section!.CourseId && r.CoordId == e.CoordId)
            ?? normal.FirstOrDefault(r => r.Status == "Completed" && r.RequestedSectionId == e.SectionId);
        var rows = enrollments.Select(e => new Props { ["e"] = e, ["request"] = e.CoordId.HasValue ? Behind(e) : null }).ToList();

        var latest = rows.FirstOrDefault(row => row["request"] != null);   

        var requests = special.Cast<Models.Concerns.IsRequest>().Concat(normal)
            .Where(r => r.Status == "Completed" || StudentRequests.OpenOf(r).Contains(r.Status))
            .OrderByDescending(r => StudentRequests.SubmittedDate(r)).ToList();

        return new Props
        {
            ["student"] = student,
            ["rows"] = rows,
            ["credits"] = rows.Sum(row => row.Get<Enrollment>("e").Section!.Course!.CourseCreditHours),
            ["latest"] = latest,
            ["requests"] = requests,
        };
    }

    
    public static string BehindLine(object r)
    {
        if (r is SpecialRequest s)
        {
            return s.SreqCaseType + ", " + (s.Status == "Completed" || s.Status == "Accepted"
                ? "accepted " + s.SreqHodDecisionDate?.ToString("d MMM") : "still under review");
        }
        var n = (NormalRequest)r;

        return (n.CurrentSectionId.HasValue ? "Change section " : "Add course ") + n.Course!.CourseCode + ", "
            + (n.Status == "Completed" ? "completed " + n.NreqClosedDate?.ToString("d MMM") : "still under process");
    }
}
