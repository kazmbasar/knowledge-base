using KnowledgeBase.Application.DTOs;

namespace KnowledgeBase.Application.Interfaces;

public interface IChatService
{
    Task<ChatResponseDto> SendMessageAsync(ChatRequestDto request, CancellationToken cancellationToken = default);
    Task<ChatHistoryDto> GetChatHistoryAsync(string sessionId, CancellationToken cancellationToken = default);
    Task ClearChatHistoryAsync(string sessionId, CancellationToken cancellationToken = default);
}
