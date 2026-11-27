
using JicRss.Data;
using JicRss.Models;
using JicRss.Support;
using JicRss.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.Admin;







[Authorize(Roles = "admin")]
public class UserController : Controller
{
    
    public record RoleDef(Type Model, string Label, string One, string Id, string Prefix,
        Func<AppDbContext, Task<int>> Count, Func<AppDbContext, Task<int>> CountActive);

    public static readonly IReadOnlyDictionary<string, RoleDef> ROLES = new Dictionary<string, RoleDef>
    {
        ["student"] = new(typeof(Student), "Students", "Student", "student_university_id", Student.PREFIX,
            db => db.Students.CountAsync(), db => db.Students.CountAsync(x => x.StudentIsActive)),
        ["advisor"] = new(typeof(AcademicAdvisor), "Academic advisors", "Academic advisor", "advisor_staff_id", AcademicAdvisor.PREFIX,
            db => db.AcademicAdvisors.CountAsync(), db => db.AcademicAdvisors.CountAsync(x => x.AdvisorIsActive)),
        ["hod"] = new(typeof(HeadOfDepartment), "Heads of department", "Head of department", "hod_staff_id", HeadOfDepartment.PREFIX,
            db => db.HeadsOfDepartment.CountAsync(), db => db.HeadsOfDepartment.CountAsync(x => x.HodIsActive)),
        ["coordinator"] = new(typeof(SchedulingCoordinator), "Coordinators", "Scheduling coordinator", "coord_staff_id", SchedulingCoordinator.PREFIX,
            db => db.SchedulingCoordinators.CountAsync(), db => db.SchedulingCoordinators.CountAsync(x => x.CoordIsActive)),
        ["admin"] = new(typeof(Administrator), "Administrators", "Administrator", "admin_staff_id", Administrator.PREFIX,
            db => db.Administrators.CountAsync(), db => db.Administrators.CountAsync(x => x.AdminIsActive)),
    };

    public const int PER_PAGE = 10;

    
    [HttpGet("admin/users", Name = "admin.users.index")]
    public async Task<IActionResult> Index(string? role, string? q, int page = 1)
    {
        role = role != null && ROLES.ContainsKey(role) ? role : "student";
        q = (q ?? "").Trim();
        var def = ROLES[role];
        var p = def.Prefix;

        var rows = role switch
        {
            "student" => await Page(Db.Students.Include(x => x.Department), role, q, page),
            "advisor" => await Page(Db.AcademicAdvisors.Include(x => x.Department), role, q, page),
            "hod" => await Page(Db.HeadsOfDepartment.Include(x => x.Department), role, q, page),
            "coordinator" => await Page(Db.SchedulingCoordinators.Include(x => x.Department), role, q, page),
            _ => await Page(Db.Administrators, role, q, page),   
        };

        var counts = new Dictionary<string, int>();
        foreach (var (key, r) in ROLES) counts[key] = await r.Count(Db);   

        return ViewOf("Admin/Users/Index", new Props { ["role"] = role, ["q"] = q, ["rows"] = rows, ["counts"] = counts, ["p"] = p });
    }

    
    private async Task<Paginator<Account>> Page<T>(IQueryable<T> query, string role, string q, int page) where T : Account
    {
        var def = ROLES[role];
        var pascal = Str.Pascal(def.Prefix);
        var idProp = Str.Pascal(def.Id);
        if (q != "")
            query = query.Where(x => EF.Property<string>(x, idProp).Contains(q)
                || EF.Property<string>(x, pascal + "Fname").Contains(q)
                || EF.Property<string>(x, pascal + "Lname").Contains(q)
                || EF.Property<string>(x, pascal + "Email").Contains(q));
        var pg = await query.OrderBy(x => EF.Property<string>(x, pascal + "Fname")).PaginateAsync(PER_PAGE, page, Request);

        return new Paginator<Account>(pg.Items.Cast<Account>().ToList(), pg.Total, pg.PerPage, pg.CurrentPage) { Path = pg.Path, Query = pg.Query };
    }

    
    [HttpGet("admin/users/create", Name = "admin.users.create")]
    public async Task<IActionResult> Create(string? role)
    {
        role = role != null && ROLES.ContainsKey(role) ? role : "student";

        return ViewOf("Admin/Users/Form", new Props { ["role"] = role, ["user"] = null, ["departments"] = await DepartmentsFor(role) });
    }

    
    [HttpPost("admin/users", Name = "admin.users.store")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Store(UserFormRequest request)
    {
        var role = ROLES.ContainsKey(request.Role) ? request.Role : throw Abort(404);
        if (!ValidateForm(request)) return BackWithErrors();
        Account user = role switch
        {
            "student" => new Student(), "advisor" => new AcademicAdvisor(), "hod" => new HeadOfDepartment(),
            "coordinator" => new SchedulingCoordinator(), _ => new Administrator(),
        };
        Fill(user, role, request.Validated());
        Db.Add(user);
        await Db.SaveChangesAsync();   

        With("ok", new[] { "Account created for " + user.FullName + ".", "They can log in with " + user.Email + "." });
        return RedirectToNamed("admin.users.index", new { role });
    }

    
    [HttpGet("admin/users/{role:regex(^(student|advisor|hod|coordinator|admin)$)}/{id:int}/edit", Name = "admin.users.edit")]
    public async Task<IActionResult> Edit(string role, int id)
    {
        var user = await Find(role, id);

        return ViewOf("Admin/Users/Form", new Props { ["role"] = role, ["user"] = user, ["departments"] = await DepartmentsFor(role, user) });
    }

    
    [HttpPut("admin/users/{role:regex(^(student|advisor|hod|coordinator|admin)$)}/{id:int}", Name = "admin.users.update")]
    [HttpPost("admin/users/{role:regex(^(student|advisor|hod|coordinator|admin)$)}/{id:int}")]   
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(UserFormRequest request, string role, int id)
    {
        var user = await Find(role, id);
        request.Role = role;
        request.User = user;
        if (!ValidateForm(request)) return BackWithErrors();
        Fill(user, role, request.Validated());
        await Db.SaveChangesAsync();

        With("ok", new[] { "Account of " + user.FullName + " updated.", "" });
        return RedirectToNamed("admin.users.index", new { role });
    }

    
    [HttpDelete("admin/users/{role:regex(^(student|advisor|hod|coordinator|admin)$)}/{id:int}", Name = "admin.users.destroy")]
    [HttpPost("admin/users/{role:regex(^(student|advisor|hod|coordinator|admin)$)}/{id:int}/delete")]   
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Destroy(string role, int id)
    {
        var user = await Find(role, id);
        var name = user.FullName;
        try
        {
            Db.Remove(user);
            await Db.SaveChangesAsync();   
        }
        catch (DbUpdateException)   
        {
            Db.ChangeTracker.Clear();
            With("bad", new[] { name + " cannot be deleted.",
                "The account is linked to requests, registrations or departments. Deactivate it instead — it keeps the history intact." });
            return Back();
        }

        With("ok", new[] { "Account of " + name + " deleted.", "" });
        return RedirectToNamed("admin.users.index", new { role });
    }

    
    private async Task<List<Department>> DepartmentsFor(string role, Account? user = null)
    {
        var q = Db.Departments.AsQueryable();
        if (role == "hod")
        {
            var current = user?.DeptIdValue;
            q = q.Where(d => d.Head == null || d.DeptId == current);   
        }
        return await q.OrderBy(d => d.DeptName).ToListAsync();
    }

    private async Task<Account> Find(string role, int id)
    {
        AbortUnless(ROLES.ContainsKey(role), 404);

        Account? found = role switch
        {
            "student" => await Db.Students.FindAsync(id),
            "advisor" => await Db.AcademicAdvisors.FindAsync(id),
            "hod" => await Db.HeadsOfDepartment.FindAsync(id),
            "coordinator" => await Db.SchedulingCoordinators.FindAsync(id),
            _ => await Db.Administrators.FindAsync(id),
        };
        return found ?? throw Abort(404);   
    }

    private static void Fill(Account user, string role, Dictionary<string, object?> d)
    {
        user.StaffId = (string)d["staff_id"]!;
        user.Fname = (string)d["first_name"]!;
        user.Lname = (string)d["last_name"]!;
        user.EmailValue = (string)d["email"]!;
        user.Phone = (string)d["phone"]!;
        user.IsActiveValue = (bool)d["is_active"]!;
        if (!string.IsNullOrEmpty((string?)d["password"]))
            user.PasswordHash = Hash.Make((string)d["password"]!);
        if (role != "admin")
            user.DeptIdValue = (int)d["dept_id"]!;
        if (user is Student s)
        {
            s.StudentAcademicLevel = (byte)(int)d["academic_level"]!;
            s.StudentGpa = (decimal?)d["gpa"];
            s.StudentCompletedHours = (short?)(int?)d["completed_hours"];
        }
    }
}
