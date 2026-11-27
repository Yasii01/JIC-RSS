
using JicRss.Models;
using JicRss.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace JicRss.Controllers.Staff;





[Authorize(Roles = "advisor,hod,coordinator")]
public abstract class StaffController : Controller
{
    public const int PER_PAGE = 10;

    
    protected async Task<Account> Me() => (await CurrentAccountAsync())!;

    
    protected async Task<SpecialRequest> Special(int id)
    {
        var dept = (await Me()).DeptIdValue;

        return await Db.SpecialRequests
            .Where(r => r.SreqId == id && r.SreqStatus != "Draft" && r.Student!.DeptId == dept)   
            .Include(r => r.Student!).ThenInclude(s => s.Department)
            .Include(r => r.Course).Include(r => r.Advisor).Include(r => r.Hod).Include(r => r.Coordinator)
            .Include(r => r.Documents).Include(r => r.History)
            .FirstOrDefaultAsync() ?? throw Abort(404);   
    }

    
    protected async Task<Props> Decided(string role, string? filterQ, string? qQ)
    {
        var me = await Me();
        var all = role == "advisor"
            ? await Db.SpecialRequests.Where(r => r.AdvisorId == me.Key && r.SreqAdvisorDecision != null)
                .Include(r => r.Student).Include(r => r.Course).Include(r => r.Documents).OrderByDescending(r => r.SreqAdvisorDecisionDate).ToListAsync()
            : await Db.SpecialRequests.Where(r => r.HodId == me.Key && r.SreqHodDecision != null)
                .Include(r => r.Student).Include(r => r.Course).Include(r => r.Documents).OrderByDescending(r => r.SreqHodDecisionDate).ToListAsync();
        string? Decision(SpecialRequest r) => role == "advisor" ? r.SreqAdvisorDecision : r.SreqHodDecision;
        var decision = role == "advisor" ? "sreq_advisor_decision" : "sreq_hod_decision";
        var date = role == "advisor" ? "sreq_advisor_decision_date" : "sreq_hod_decision_date";

        var filter = filterQ is "accepted" or "rejected" ? filterQ : "all";
        var q = (qQ ?? "").Trim();
        var counts = new Dictionary<string, int>
        {
            ["all"] = all.Count,
            ["accepted"] = all.Count(r => Decision(r) == "Accepted"),
            ["rejected"] = all.Count(r => Decision(r) == "Rejected"),
        };
        var rows = all.Where(r => filter == "all" || Decision(r) == char.ToUpper(filter[0]) + filter[1..])   
            .Where(r => StaffRequests.Matches(r, q)).ToList();

        var paginator = Paginator<SpecialRequest>.Of(rows, PER_PAGE, Request, "filter", "q");

        return new Props
        {
            ["role"] = role, ["filter"] = filter, ["q"] = q, ["counts"] = counts, ["paginator"] = paginator,
            ["decision"] = decision, ["date"] = date,
        };
    }

    
    protected async Task<Props> Listing(string role, string? filterQ, string? qQ)
    {
        var all = await StaffRequests.Query(Db, role, (await Me()).DeptIdValue!.Value).ToListAsync();
        var filter = filterQ != null && StaffRequests.FILTERS.ContainsKey(filterQ) ? filterQ : "all";
        var q = (qQ ?? "").Trim();

        var counts = new Dictionary<string, int> { ["all"] = all.Count };
        foreach (var f in StaffRequests.FILTERS.Keys)
            if (f != "all")
                counts[f] = all.Count(r => StaffRequests.Bucket(r, role) == f);
        var rows = all.Where(r => filter == "all" || StaffRequests.Bucket(r, role) == filter)
            .Where(r => StaffRequests.Matches(r, q)).ToList();

        var paginator = Paginator<SpecialRequest>.Of(rows, PER_PAGE, Request, "filter", "q");

        return new Props { ["role"] = role, ["filter"] = filter, ["q"] = q, ["counts"] = counts, ["rows"] = rows, ["paginator"] = paginator };
    }
}
