
using JicRss.Support;
using JicRss.Support.Exceptions;
using JicRss.Support.Services;
using JicRss.ViewModels;

namespace JicRss.Controllers.StudentArea;


public class QueueController : StudentController
{
    private readonly QueueService _queue;

    public QueueController(QueueService queue) { _queue = queue; }

    
    [HttpPost("student/queue", Name = "student.queue.join")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(JoinQueueRequest request)
    {
        if (!ValidateForm(request)) return BackWithErrors();
        var data = request.Validated();

        try
        {
            var ticket = await _queue.Join(await StudentAsync(), (string)data["ticket_reason"]!);
            With("ok", new[] { "You joined the waiting queue — ticket " + ticket.TicketNumber + ".", "Your position updates every 30 seconds." });
            return Back();
        }
        catch (DomainException)
        {
            With("bad", new[] { "You are already in the queue.", "Your ticket is shown below." });
            return Back();
        }
    }

    
    [HttpDelete("student/queue", Name = "student.queue.leave")]
    [HttpPost("student/queue/leave")]   
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Leave()
    {
        await _queue.Cancel(await StudentAsync());

        With("ok", new[] { "You left the waiting queue.", "" });
        return Back();
    }

    
    
    [HttpGet("student/queue/status", Name = "student.queue.status")]
    public async Task<IActionResult> Status() => Json(await _queue.Status(await StudentAsync()));
}
