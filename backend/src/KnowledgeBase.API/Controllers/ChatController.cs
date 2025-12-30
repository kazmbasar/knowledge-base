using KnowledgeBase.Application.DTOs;
using KnowledgeBase.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeBase.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;
    private readonly ILogger<ChatController> _logger;

    public ChatController(IChatService chatService, ILogger<ChatController> logger)
    {
        _chatService = chatService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage([FromBody] ChatRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { error = "Message cannot be empty" });

        try
        {
            var result = await _chatService.SendMessageAsync(request, cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process chat message");
            return StatusCode(500, new { error = "Failed to process message. Make sure Ollama is running." });
        }
    }

    [HttpGet("history/{sessionId}")]
    public async Task<IActionResult> GetHistory(string sessionId, CancellationToken cancellationToken)
    {
        var result = await _chatService.GetChatHistoryAsync(sessionId, cancellationToken);
        return Ok(result);
    }

    [HttpDelete("history/{sessionId}")]
    public async Task<IActionResult> ClearHistory(string sessionId, CancellationToken cancellationToken)
    {
        await _chatService.ClearChatHistoryAsync(sessionId, cancellationToken);
        return NoContent();
    }
}
