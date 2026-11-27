
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JicRss.Models.Concerns;

namespace JicRss.Models;


[Table("request_status_history")]
public class RequestStatusHistory : ErdTable
{
    public static readonly string[] ROLES = { "Student", "Academic Advisor", "Head of Department", "Scheduling Coordinator", "Administrator", "System" };

    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("hist_id")] public int HistId { get; set; }
    [Column("hist_request_type")] public string HistRequestType { get; set; } = "";
    
    [Column("hist_old_status")] public string? HistOldStatus { get; set; }
    [Column("hist_new_status")] public string HistNewStatus { get; set; } = "";
    
    [Column("hist_change_date", TypeName = "datetime2(0)")] public DateTime HistChangeDate { get; set; }
    [Column("hist_changed_by_role")] public string HistChangedByRole { get; set; } = "";
    [Column("hist_note")] public string? HistNote { get; set; }
    [Column("nreq_id")] public int? NreqId { get; set; }
    [Column("sreq_id")] public int? SreqId { get; set; }

    
    
    public NormalRequest? NormalRequest { get; set; }

    
    public SpecialRequest? SpecialRequest { get; set; }
}
