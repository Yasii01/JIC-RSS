
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using JicRss.Models.Concerns;

namespace JicRss.Models;

[Table("queue_tickets")]
public class QueueTicket : ErdTable
{
    
    public static readonly string[] LIVE = { "Waiting", "Called" };

    
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("ticket_id")] public int TicketId { get; set; }
    
    [Column("ticket_number")] public string TicketNumber { get; set; } = "";
    [Column("ticket_reason")] public string TicketReason { get; set; } = "";
    
    [Column("ticket_join_time", TypeName = "datetime2(0)")] public DateTime TicketJoinTime { get; set; }
    
    [Column("ticket_call_time", TypeName = "datetime2(0)")] public DateTime? TicketCallTime { get; set; }
    
    [Column("ticket_end_time", TypeName = "datetime2(0)")] public DateTime? TicketEndTime { get; set; }
    [Column("ticket_status")] public string TicketStatus { get; set; } = "Waiting";
    [Column("student_id")] public int StudentId { get; set; }
    [Column("coord_id")] public int? CoordId { get; set; }

    
    
    public Student? Student { get; set; }

    
    public SchedulingCoordinator? Coordinator { get; set; }
}
