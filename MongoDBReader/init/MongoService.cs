using MongoDB.Bson;
using MongoDB.Driver;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Data;

namespace MongoDBReader
{
    public class MongoService
    {
        private readonly IMongoDatabase _database;

        public MongoService(string connectionString, string databaseName)
        {
            var client = new MongoClient("mongodb+srv://dndatabase:dndatabase@dndbot.aie6mre.mongodb.net/?appName=DnDBot");
            _database = client.GetDatabase("discord_bot");
        }

        public async Task<List<string>> GetCollectionsAsync()
        {
            return await _database.ListCollectionNames().ToListAsync();
        }

        public async Task<List<BsonDocument>> GetDocumentsAsync(string collectionName)
        {
            var collection = _database.GetCollection<BsonDocument>(collectionName);
            return await collection.Find(new BsonDocument()).ToListAsync();
        }
        public async Task UpdateUserAsync(string collectionName, BsonDocument document)
        {
            var collection = _database.GetCollection<BsonDocument>(collectionName);

            var filter = Builders<BsonDocument>.Filter.Eq("_id", document["_id"]);

            await collection.ReplaceOneAsync(filter, document);
        }

    }
}