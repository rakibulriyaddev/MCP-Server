using ChatApp.Models;
using ChatApp.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace ChatApp.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly AiService _aiService;
    private readonly MessageService _messageService;
    private readonly ThreadService _threadService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(
        AiService aiService,
        MessageService messageService,
        ThreadService threadService,
        ILogger<ChatController> logger)
    {
        _aiService = aiService;
        _messageService = messageService;
        _threadService = threadService;
        _logger = logger;
    }

    [HttpPost]
    public async Task SendMessage([FromBody] ChatRequest request, CancellationToken cancellationToken)
    {
        Response.Headers["Content-Type"] = "text/event-stream; charset=utf-8";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";
        Response.Headers["Connection"] = "keep-alive";

        await Response.Body.FlushAsync(cancellationToken);

        var userMessage = new Message
        {
            ThreadId = request.ThreadId,
            Role = "user",
            Content = request.Content,
            CreatedAt = DateTime.UtcNow
        };
        await _messageService.SaveAsync(userMessage);

        var history = await _messageService.GetByThreadIdAsync(request.ThreadId);
        var historyWithoutLast = history
            .Where(m => m.Id != userMessage.Id)
            .Select(m => (m.Role, m.Content))
            .ToList();

        var isFirstMessage = historyWithoutLast.Count == 0;

        var assistantContent = new StringBuilder();

        try
        {
            await foreach (var chunk in _aiService.StreamResponseAsync(request.Content, historyWithoutLast, cancellationToken))
            {
                assistantContent.Append(chunk);
                var escaped = JsonSerializer.Serialize(chunk);
                var line = $"data: {escaped}\n\n";
                var bytes = Encoding.UTF8.GetBytes(line);
                await Response.Body.WriteAsync(bytes, cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Stream cancelled for thread {ThreadId}", request.ThreadId);
        }

        var assistantMessage = new Message
        {
            ThreadId = request.ThreadId,
            Role = "assistant",
            Content = assistantContent.ToString(),
            CreatedAt = DateTime.UtcNow
        };
        await _messageService.SaveAsync(assistantMessage);

        if (isFirstMessage)
        {
            await _threadService.SetTitleFromFirstMessageAsync(request.ThreadId, request.Content);
        }
        await _threadService.TouchAsync(request.ThreadId);

        var doneBytes = Encoding.UTF8.GetBytes("data: [DONE]\n\n");
        await Response.Body.WriteAsync(doneBytes, cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}

public record ChatRequest(string ThreadId, string UserId, string Content);
