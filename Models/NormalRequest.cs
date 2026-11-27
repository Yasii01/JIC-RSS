
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JicRss.Models.Concerns;

namespace JicRss.Models;

[Table("normal_requests")]
public class NormalRequest : ErdTable, IsRequest
{
    public const string TYPE = "Normal";
    public const string PREFIX = "nreq";
    public const string NUMBER_PREFIX = "NR";

    public static readonly string[] STATUSES = { "Draft", "New", "Under Process", "Completed", "Rejected", "Cancelled" };
    public static readonly string[] OPEN = { "New", "Under Process" };
    public static readonly string[] REASONS = { "Section is full", "Time conflict", "Course missing from my schedule", "Missed my registration day", "Other" };
    public static readonly string[] PRIORITIES = { "High", "Medium", "Low" };

    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("nreq_id")] public int NreqId { get; set; }
    
    [Column("nreq_number")] public string NreqNumber { get; set; } = "";
    [Column("nreq_description")] public string NreqDescription { get; set; } = "";
    [Column("nreq_status")] public string NreqStatus { get; set; } = "Draft";
    [Column("nreq_priority")] public string NreqPriority { get; set; } = "Medium";
    
    [Column("nreq_submitted_date", TypeName = "datetime2(0)")] public DateTime? NreqSubmittedDate { get; set; }
    [Column("nreq_coordinator_comment")] public string? NreqCoordinatorComment { get; set; }
    
    [Column("nreq_closed_date", TypeName = "datetime2(0)")] public DateTime? NreqClosedDate { get; set; }
    [Column("student_id")] public int StudentId { get; set; }
    [Column("course_id")] public int CourseId { get; set; }
    
    [Column("current_section_id")] public int? CurrentSectionId { get; set; }
    [Column("requested_section_id")] public int? RequestedSectionId { get; set; }
    [Column("coord_id")] public int? CoordId { get; set; }
    
    [Column("nreq_reason")] public string NreqReason { get; set; } = "";

    
    [NotMapped] public string Type => TYPE;
    [NotMapped] string IsRequest.Prefix => PREFIX;
    [NotMapped] public string NumberPrefix => NUMBER_PREFIX;
    [NotMapped] public int Key => NreqId;
    [NotMapped] public string Status { get => NreqStatus; set => NreqStatus = value; }
    [NotMapped] public string Number { get => NreqNumber; set => NreqNumber = value; }
    
    public ICollection<RequestStatusHistory> History { get; set; } = new List<RequestStatusHistory>();

    
    
    public Student? Student { get; set; }

    
    public Course? Course { get; set; }

    
    public Section? CurrentSection { get; set; }

    
    public Section? RequestedSection { get; set; }

    
    public SchedulingCoordinator? Coordinator { get; set; }
}
