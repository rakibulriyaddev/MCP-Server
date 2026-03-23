using ChatApp.Models;
using ChatApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChatApp.Controllers;

[ApiController]
[Route("api/threads")]
public class ThreadsController : ControllerBase
{
    private readonly ThreadService _threadService;
    private readonly MessageService _messageService;

    public ThreadsController(ThreadService threadService, MessageService messageService)
    {
        _threadService = threadService;
        _messageService = messageService;
    }

    [HttpGet]
    public async Task<IActionResult> GetThreads([FromQuery] string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return BadRequest(new { error = "userId is required" });

        var threads = await _threadService.GetByUserIdAsync(userId);
        return Ok(threads);
    }

    [HttpPost]
    public async Task<IActionResult> CreateThread([FromBody] CreateThreadRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
            return BadRequest(new { error = "userId is required" });

        var thread = await _threadService.CreateAsync(request.UserId);
        return CreatedAtAction(nameof(GetThreads), new { userId = request.UserId }, thread);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteThread(string id)
    {
        await _threadService.DeleteAsync(id);
        await _messageService.DeleteByThreadIdAsync(id);
        return NoContent();
    }

    [HttpGet("{threadId}/messages")]
    public async Task<IActionResult> GetMessages(string threadId)
    {
        var messages = await _messageService.GetByThreadIdAsync(threadId);
        return Ok(messages);
    }
}

public record CreateThreadRequest(string UserId);
