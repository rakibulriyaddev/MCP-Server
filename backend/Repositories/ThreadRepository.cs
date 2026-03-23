using ChatApp.Models;
using ChatApp.Settings;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace ChatApp.Repositories;

public class ThreadRepository
{
    private readonly IMongoCollection<Models.Thread> _collection;

    public ThreadRepository(IMongoClient client, IOptions<MongoDbSettings> settings)
    {
        var db = client.GetDatabase(settings.Value.DatabaseName);
        _collection = db.GetCollection<Models.Thread>("threads");
    }

    public async Task<List<Models.Thread>> GetByUserIdAsync(string userId) =>
        await _collection.Find(t => t.UserId == userId)
            .SortByDescending(t => t.UpdatedAt)
            .ToListAsync();

    public async Task<Models.Thread?> GetByIdAsync(string id) =>
        await _collection.Find(t => t.Id == id).FirstOrDefaultAsync();

    public async Task CreateAsync(Models.Thread thread) =>
        await _collection.InsertOneAsync(thread);

    public async Task UpdateTitleAsync(string id, string title)
    {
        var update = Builders<Models.Thread>.Update
            .Set(t => t.Title, title)
            .Set(t => t.UpdatedAt, DateTime.UtcNow);
        await _collection.UpdateOneAsync(t => t.Id == id, update);
    }

    public async Task TouchAsync(string id)
    {
        var update = Builders<Models.Thread>.Update.Set(t => t.UpdatedAt, DateTime.UtcNow);
        await _collection.UpdateOneAsync(t => t.Id == id, update);
    }

    public async Task DeleteAsync(string id) =>
        await _collection.DeleteOneAsync(t => t.Id == id);
}
