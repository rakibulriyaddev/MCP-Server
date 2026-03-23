using ChatApp.Models;
using ChatApp.Settings;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace ChatApp.Repositories;

public class MessageRepository
{
    private readonly IMongoCollection<Message> _collection;

    public MessageRepository(IMongoClient client, IOptions<MongoDbSettings> settings)
    {
        var db = client.GetDatabase(settings.Value.DatabaseName);
        _collection = db.GetCollection<Message>("messages");
    }

    public async Task<List<Message>> GetByThreadIdAsync(string threadId) =>
        await _collection.Find(m => m.ThreadId == threadId)
            .SortBy(m => m.CreatedAt)
            .ToListAsync();

    public async Task CreateAsync(Message message) =>
        await _collection.InsertOneAsync(message);

    public async Task DeleteByThreadIdAsync(string threadId) =>
        await _collection.DeleteManyAsync(m => m.ThreadId == threadId);
}
