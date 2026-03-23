using ChatApp.Models;
using ChatApp.Repositories;

namespace ChatApp.Services;

public class MessageService
{
    private readonly MessageRepository _messageRepository;

    public MessageService(MessageRepository messageRepository)
    {
        _messageRepository = messageRepository;
    }

    public Task<List<Message>> GetByThreadIdAsync(string threadId) =>
        _messageRepository.GetByThreadIdAsync(threadId);

    public Task SaveAsync(Message message) =>
        _messageRepository.CreateAsync(message);

    public Task DeleteByThreadIdAsync(string threadId) =>
        _messageRepository.DeleteByThreadIdAsync(threadId);
}
