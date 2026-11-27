
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JicRss.Models.Concerns;

namespace JicRss.Models;

[Table("special_requests")]
public class SpecialRequest : ErdTable, IsRequest
{
    public const string TYPE = "Special";
    public const string PREFIX = "sreq";
    public const string NUMBER_PREFIX = "SR";

    public static readonly string[] STATUSES = { "Draft", "With Advisor", "With Head of Department", "Accepted", "Completed", "Rejected", "Cancelled" };
    public static readonly string[] OPEN = { "With Advisor", "With Head of Department", "Accepted" };
    public static readonly string[] CASE_TYPES = { "Prerequisite Exemption Form", "Course Substitution", "Credit Overload", "Graduation Exception", "Late Withdrawal" };
    public static readonly string[] PRIORITIES = { "High", "Medium", "Low" };

    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("sreq_id")] public int SreqId { get; set; }
    
    [Column("sreq_number")] public string SreqNumber { get; set; } = "";
    [Column("sreq_case_type")] public string SreqCaseType { get; set; } = "";
    [Column("sreq_description")] public string SreqDescription { get; set; } = "";
    [Column("sreq_status")] public string SreqStatus { get; set; } = "Draft";
    [Column("sreq_priority")] public string SreqPriority { get; set; } = "Medium";
    
    [Column("sreq_submitted_date", TypeName = "datetime2(0)")] public DateTime? SreqSubmittedDate { get; set; }
    [Column("sreq_advisor_decision")] public string? SreqAdvisorDecision { get; set; }
    [Column("sreq_advisor_comment")] public string? SreqAdvisorComment { get; set; }
    
    [Column("sreq_advisor_decision_date", TypeName = "datetime2(0)")] public DateTime? SreqAdvisorDecisionDate { get; set; }
    [Column("sreq_hod_decision")] public string? SreqHodDecision { get; set; }
    [Column("sreq_hod_comment")] public string? SreqHodComment { get; set; }
    
    [Column("sreq_hod_decision_date", TypeName = "datetime2(0)")] public DateTime? SreqHodDecisionDate { get; set; }
    [Column("sreq_coordinator_comment")] public string? SreqCoordinatorComment { get; set; }
    
    [Column("sreq_closed_date", TypeName = "datetime2(0)")] public DateTime? SreqClosedDate { get; set; }
    [Column("student_id")] public int StudentId { get; set; }
    [Column("course_id")] public int CourseId { get; set; }
    [Column("advisor_id")] public int? AdvisorId { get; set; }
    [Column("hod_id")] public int? HodId { get; set; }
    [Column("coord_id")] public int? CoordId { get; set; }

    
    [NotMapped] public string Type => TYPE;
    [NotMapped] string IsRequest.Prefix => PREFIX;
    [NotMapped] public string NumberPrefix => NUMBER_PREFIX;
    [NotMapped] public int Key => SreqId;
    [NotMapped] public string Status { get => SreqStatus; set => SreqStatus = value; }
    [NotMapped] public string Number { get => SreqNumber; set => SreqNumber = value; }
    
    public ICollection<RequestStatusHistory> History { get; set; } = new List<RequestStatusHistory>();

    
    
    public Student? Student { get; set; }

    
    public Course? Course { get; set; }

    
    public AcademicAdvisor? Advisor { get; set; }

    
    public HeadOfDepartment? Hod { get; set; }

    
    public SchedulingCoordinator? Coordinator { get; set; }

    
    public ICollection<SpecialRequestDocument> Documents { get; set; } = new List<SpecialRequestDocument>();

    
    [NotMapped] public int DocumentsCount => Documents.Count;

    
    [NotMapped]
    public int SignatureCount =>
        (SreqAdvisorDecision == "Accepted" ? 1 : 0) + (SreqHodDecision == "Accepted" ? 1 : 0);
}
