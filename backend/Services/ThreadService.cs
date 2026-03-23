using ChatApp.Models;
using ChatApp.Repositories;

namespace ChatApp.Services;

public class ThreadService
{
    private readonly ThreadRepository _threadRepository;

    public ThreadService(ThreadRepository threadRepository)
    {
        _threadRepository = threadRepository;
    }

    public Task<List<Models.Thread>> GetByUserIdAsync(string userId) =>
        _threadRepository.GetByUserIdAsync(userId);

    public async Task<Models.Thread> CreateAsync(string userId)
    {
        var thread = new Models.Thread
        {
            UserId = userId,
            Title = "New Chat",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        await _threadRepository.CreateAsync(thread);
        return thread;
    }

    public async Task SetTitleFromFirstMessageAsync(string threadId, string firstMessage)
    {
        var title = firstMessage.Length > 60
            ? firstMessage[..60].TrimEnd() + "…"
            : firstMessage.Trim();
        await _threadRepository.UpdateTitleAsync(threadId, title);
    }

    public Task TouchAsync(string threadId) =>
        _threadRepository.TouchAsync(threadId);

    public Task DeleteAsync(string threadId) =>
        _threadRepository.DeleteAsync(threadId);
}
