
using JicRss.Models;
using JicRss.Support;
using JicRss.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.Admin;





[Authorize(Roles = "admin")]
public class CatalogController : Controller
{
    

    
    [HttpGet("admin/departments", Name = "admin.departments.index")]
    public async Task<IActionResult> Departments()
    {
        
        var rows = await Db.Departments.Include(d => d.Head).Include(d => d.Administrator).OrderBy(d => d.DeptName).ToListAsync();
        foreach (var d in rows)
        {
            d.StudentsCount = await Db.Students.CountAsync(x => x.DeptId == d.DeptId);
            d.CoursesCount = await Db.Courses.CountAsync(x => x.DeptId == d.DeptId);
            d.AdvisorsCount = await Db.AcademicAdvisors.CountAsync(x => x.DeptId == d.DeptId);
            d.CoordinatorsCount = await Db.SchedulingCoordinators.CountAsync(x => x.DeptId == d.DeptId);
        }

        return ViewOf("Admin/Departments/Index", new Props { ["rows"] = rows });
    }

    
    [HttpGet("admin/departments/create", Name = "admin.departments.create")]
    public async Task<IActionResult> CreateDepartment()
        => ViewOf("Admin/Departments/Form", new Props { ["d"] = null, ["admins"] = await Db.Administrators.OrderBy(a => a.AdminFname).ToListAsync() });

    
    [HttpPost("admin/departments", Name = "admin.departments.store")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StoreDepartment(DepartmentFormRequest request)
    {
        if (!ValidateForm(request)) return BackWithErrors();
        var d = new Department();
        Fill(d, request.Validated());   
        Db.Departments.Add(d);
        await Db.SaveChangesAsync();

        With("ok", new[] { d.DeptName + " created.", "Add its head of department, advisors and coordinators in Users." });
        return RedirectToNamed("admin.departments.index");
    }

    
    [HttpGet("admin/departments/{id:int}/edit", Name = "admin.departments.edit")]
    public async Task<IActionResult> EditDepartment(int id)
        => ViewOf("Admin/Departments/Form", new Props
        {
            ["d"] = await Db.Departments.FindAsync(id) ?? throw Abort(404),   
            ["admins"] = await Db.Administrators.OrderBy(a => a.AdminFname).ToListAsync(),
        });

    
    [HttpPut("admin/departments/{id:int}", Name = "admin.departments.update")]
    [HttpPost("admin/departments/{id:int}")]   
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDepartment(DepartmentFormRequest request, int id)
    {
        var d = await Db.Departments.FindAsync(id) ?? throw Abort(404);
        request.IgnoreDeptId = d.DeptId;
        if (!ValidateForm(request)) return BackWithErrors();
        Fill(d, request.Validated());
        await Db.SaveChangesAsync();

        With("ok", new[] { d.DeptName + " updated.", "" });
        return RedirectToNamed("admin.departments.index");
    }

    private static void Fill(Department d, Dictionary<string, object?> data)
    {
        d.DeptCode = (string)data["dept_code"]!;
        d.DeptName = (string)data["dept_name"]!;
        d.DeptEmail = (string)data["dept_email"]!;
        d.DeptPhone = (string)data["dept_phone"]!;
        d.AdminId = (int)data["admin_id"]!;
    }

    

    
    [HttpGet("admin/courses", Name = "admin.courses.index")]
    public async Task<IActionResult> Courses(int? dept, string? q, int page = 1)
    {
        var deptModel = dept.HasValue ? await Db.Departments.FindAsync(dept.Value) : null;   
        q = (q ?? "").Trim();
        var query = Db.Courses.Include(c => c.Department).Include(c => c.Prerequisites).AsQueryable();
        if (deptModel != null) query = query.Where(c => c.DeptId == deptModel.DeptId);
        if (q != "") query = query.Where(c => c.CourseCode.Contains(q) || c.CourseName.Contains(q));
        var rows = await query.OrderBy(c => c.CourseCode).PaginateAsync(15, page, Request);

        
        var ids = rows.Items.Select(c => c.CourseId).ToList();
        var counts = await Db.Sections.Where(s => s.SectionSemester == Config.Semester && ids.Contains(s.CourseId))
            .GroupBy(s => s.CourseId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        foreach (var c in rows.Items) c.SectionsCount = counts.GetValueOrDefault(c.CourseId);

        var departments = await Db.Departments.OrderBy(d => d.DeptName).ToListAsync();
        foreach (var d in departments) d.CoursesCount = await Db.Courses.CountAsync(c => c.DeptId == d.DeptId);   

        return ViewOf("Admin/Courses/Index", new Props
        {
            ["rows"] = rows, ["q"] = q, ["dept"] = deptModel, ["departments"] = departments, ["total"] = await Db.Courses.CountAsync(),
        });
    }

    
    [HttpGet("admin/courses/create", Name = "admin.courses.create")]
    public async Task<IActionResult> CreateCourse()
        => ViewOf("Admin/Courses/Form", new Props { ["c"] = null }.Plus(await CourseLists()));

    
    [HttpPost("admin/courses", Name = "admin.courses.store")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StoreCourse(CourseFormRequest request)
    {
        if (!ValidateForm(request)) return BackWithErrors();
        var data = request.Validated();
        var c = await DbTransactions.RunAsync(Db, async () =>
        {
            var c = new Course();
            FillCourse(c, data);                                            
            Db.Courses.Add(c);
            await SyncPrerequisites(c, (List<int>)data["prerequisites"]!);  
            await Db.SaveChangesAsync();
            return c;
        });

        With("ok", new[] { c.CourseCode + " — " + c.CourseName + " created.", "" });
        return RedirectToNamed("admin.courses.index");
    }

    
    [HttpGet("admin/courses/{id:int}/edit", Name = "admin.courses.edit")]
    public async Task<IActionResult> EditCourse(int id)
        => ViewOf("Admin/Courses/Form", new Props
        {
            ["c"] = await Db.Courses.Include(c => c.Prerequisites).FirstOrDefaultAsync(c => c.CourseId == id) ?? throw Abort(404),   
        }.Plus(await CourseLists()));

    
    [HttpPut("admin/courses/{id:int}", Name = "admin.courses.update")]
    [HttpPost("admin/courses/{id:int}")]   
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCourse(CourseFormRequest request, int id)
    {
        var c = await Db.Courses.Include(x => x.Prerequisites).FirstOrDefaultAsync(x => x.CourseId == id) ?? throw Abort(404);
        request.IgnoreCourseId = c.CourseId;
        if (!ValidateForm(request)) return BackWithErrors();
        var data = request.Validated();
        await DbTransactions.RunAsync(Db, async () =>
        {
            FillCourse(c, data);
            await SyncPrerequisites(c, (List<int>)data["prerequisites"]!);
            await Db.SaveChangesAsync();
        });

        With("ok", new[] { c.CourseCode + " — " + c.CourseName + " updated.", "" });
        return RedirectToNamed("admin.courses.index");
    }

    private async Task<Props> CourseLists()
        => new() { ["departments"] = await Db.Departments.OrderBy(d => d.DeptName).ToListAsync(), ["all"] = await Db.Courses.OrderBy(c => c.CourseCode).ToListAsync() };

    private static void FillCourse(Course c, Dictionary<string, object?> data)
    {
        c.CourseCode = (string)data["course_code"]!;
        c.CourseName = (string)data["course_name"]!;
        c.CourseCreditHours = (byte)(int)data["course_credit_hours"]!;
        c.CourseLevel = (byte)(int)data["course_level"]!;
        c.DeptId = (int)data["dept_id"]!;
        c.CourseIsActive = (bool)data["course_is_active"]!;   
    }

    
    private async Task SyncPrerequisites(Course c, List<int> ids)
    {
        c.Prerequisites.Clear();
        foreach (var p in await Db.Courses.Where(x => ids.Contains(x.CourseId)).ToListAsync())
            c.Prerequisites.Add(p);
    }
}
