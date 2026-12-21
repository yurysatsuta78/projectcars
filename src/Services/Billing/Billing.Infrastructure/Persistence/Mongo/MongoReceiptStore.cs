using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace Billing.Infrastructure.Persistence.Mongo;

public sealed class MongoDbOptions
{
    public const string SectionName = "MongoDb";
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = "billing_receipts";
    public string CollectionName { get; set; } = "transaction_receipts";
}

internal sealed class TransactionReceiptDocument
{
    [BsonId]
    public string Id { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
    public string? LotId { get; set; }
    public string? HoldId { get; set; }
    public string Type { get; set; } = string.Empty;

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal Amount { get; set; }

    public string Currency { get; set; } = "USD";
    public string Description { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string? GatewayReference { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal BalanceAfterAvailable { get; set; }

    [BsonRepresentation(BsonType.Decimal128)]
    public decimal BalanceAfterFrozen { get; set; }

    public DateTime TimestampUtc { get; set; }
}

public sealed class MongoReceiptStore : IReceiptStore
{
    private readonly IMongoDatabase _database;
    private readonly IMongoCollection<TransactionReceiptDocument> _collection;
    private readonly ILogger<MongoReceiptStore> _logger;
    private readonly SemaphoreSlim _indexInitLock = new(1, 1);
    private volatile bool _indexesInitialized;

    public MongoReceiptStore(
        IMongoClient mongoClient,
        IOptions<MongoDbOptions> options,
        ILogger<MongoReceiptStore> logger)
    {
        var opts = options.Value;
        _database = mongoClient.GetDatabase(opts.DatabaseName);
        _collection = _database.GetCollection<TransactionReceiptDocument>(opts.CollectionName);
        _logger = logger;
    }

    public async Task<bool> PingAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MongoDB health check ping failed.");
            return false;
        }
    }

    public async Task AppendAsync(TransactionReceipt receipt, CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync(cancellationToken);

        var doc = new TransactionReceiptDocument
        {
            Id = receipt.Id.ToString("D"),
            UserId = receipt.UserId.ToString("D"),
            LotId = receipt.LotId?.ToString("D"),
            HoldId = receipt.HoldId?.ToString("D"),
            Type = receipt.Type.ToString(),
            Amount = receipt.Amount,
            Currency = receipt.Currency,
            Description = receipt.Description,
            IdempotencyKey = receipt.IdempotencyKey,
            GatewayReference = receipt.GatewayReference,
            BalanceAfterAvailable = receipt.BalanceAfterAvailable,
            BalanceAfterFrozen = receipt.BalanceAfterFrozen,
            TimestampUtc = receipt.TimestampUtc
        };

        try
        {
            await _collection.InsertOneAsync(doc, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            _logger.LogDebug("Duplicate receipt ignored for idempotency key {IdempotencyKey}", receipt.IdempotencyKey);
        }
    }

    public async Task<(IReadOnlyList<TransactionReceipt> Items, long TotalCount)> GetByUserIdAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync(cancellationToken);

        var userIdStr = userId.ToString("D");
        var filter = Builders<TransactionReceiptDocument>.Filter.Eq(x => x.UserId, userIdStr);

        var totalCount = await _collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var docs = await _collection
            .Find(filter)
            .SortByDescending(x => x.TimestampUtc)
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync(cancellationToken);

        var items = docs.Select(d => new TransactionReceipt(
            Id: Guid.Parse(d.Id),
            UserId: Guid.Parse(d.UserId),
            LotId: string.IsNullOrEmpty(d.LotId) ? null : Guid.Parse(d.LotId),
            HoldId: string.IsNullOrEmpty(d.HoldId) ? null : Guid.Parse(d.HoldId),
            Type: Enum.TryParse<ReceiptType>(d.Type, out var parsedType) ? parsedType : ReceiptType.TopUp,
            Amount: d.Amount,
            Currency: d.Currency,
            Description: d.Description,
            IdempotencyKey: d.IdempotencyKey,
            GatewayReference: d.GatewayReference,
            BalanceAfterAvailable: d.BalanceAfterAvailable,
            BalanceAfterFrozen: d.BalanceAfterFrozen,
            TimestampUtc: DateTime.SpecifyKind(d.TimestampUtc, DateTimeKind.Utc))).ToList();

        return (items, totalCount);
    }

    private async Task EnsureIndexesAsync(CancellationToken cancellationToken)
    {
        if (_indexesInitialized)
        {
            return;
        }

        await _indexInitLock.WaitAsync(cancellationToken);
        try
        {
            if (_indexesInitialized)
            {
                return;
            }

            var userTimeIndex = new CreateIndexModel<TransactionReceiptDocument>(
                Builders<TransactionReceiptDocument>.IndexKeys
                    .Ascending(x => x.UserId)
                    .Descending(x => x.TimestampUtc));

            var lotIndex = new CreateIndexModel<TransactionReceiptDocument>(
                Builders<TransactionReceiptDocument>.IndexKeys.Ascending(x => x.LotId));

            var idempotencyIndex = new CreateIndexModel<TransactionReceiptDocument>(
                Builders<TransactionReceiptDocument>.IndexKeys.Ascending(x => x.IdempotencyKey),
                new CreateIndexOptions { Unique = true });

            await _collection.Indexes.CreateManyAsync(
                [userTimeIndex, lotIndex, idempotencyIndex],
                cancellationToken);

            _indexesInitialized = true;
        }
        finally
        {
            _indexInitLock.Release();
        }
    }
}
