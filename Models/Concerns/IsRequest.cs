
namespace JicRss.Models.Concerns;







public interface IsRequest
{
    
    string Type { get; }
    
    string Prefix { get; }
    
    string NumberPrefix { get; }
    
    int Key { get; }
    
    int StudentId { get; set; }
    int CourseId { get; set; }
    int? CoordId { get; set; }
    Student? Student { get; set; }
    Course? Course { get; set; }
    SchedulingCoordinator? Coordinator { get; set; }

    
    string Status { get; set; }
    
    string Number { get; set; }

    
    ICollection<RequestStatusHistory> History { get; set; }

    
    IEnumerable<RequestStatusHistory> OrderedHistory() =>
        History.OrderBy(h => h.HistChangeDate).ThenBy(h => h.HistId);

    
    string StatusColumn() => Prefix + "_status";

    
    bool IsSpecial() => Type == "Special";

    
    string TypeSlug => Type.ToLowerInvariant();
}
