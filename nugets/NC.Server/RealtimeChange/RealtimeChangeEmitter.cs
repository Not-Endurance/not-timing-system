using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using NC.Application.Outbox;
using NC.Storage.Mongo;

namespace NC.Server.RealtimeChange;

/// <summary>
/// Sends the pending notices that documents in one collection hold to the realtime hubs. A document's whole list is taken
/// off it in the same atomic step that reads it, before anything is sent. A write that lands while those notices are being
/// sent adds its own entry, which the next tick takes.
/// </summary>
internal sealed class RealtimeChangeEmitter<TDocument> : BackgroundService
    where TDocument : class, IOutbox
{
    const string PENDING_NOTICES = "PendingNotices";
    static readonly TimeSpan INTERVAL = TimeSpan.FromSeconds(1);

    readonly string _collection;
    readonly string _database;
    readonly RealtimeHubs _hubs;
    readonly ILogger<RealtimeChangeEmitter<TDocument>> _logger;
    readonly IMongoContext _mongo;

    public RealtimeChangeEmitter(
        IMongoContext mongo,
        string database,
        string collection,
        RealtimeHubs hubs,
        ILogger<RealtimeChangeEmitter<TDocument>> logger
    )
    {
        _mongo = mongo;
        _database = database;
        _collection = collection;
        _hubs = hubs;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(INTERVAL);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await SendPending(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(
                    ex,
                    "Outbox poll of '{Collection}' failed. It will retry on the next tick.",
                    _collection
                );
            }
        }
    }

    async Task SendPending(CancellationToken cancellationToken)
    {
        var collection = _mongo.Client.GetDatabase(_database).GetCollection<TDocument>(_collection);
        var filter = Builders<TDocument>.Filter.SizeGt(PENDING_NOTICES, 0);
        var update = Builders<TDocument>.Update.Set(PENDING_NOTICES, Array.Empty<OutboxNotice>());
        var options = new FindOneAndUpdateOptions<TDocument>
        {
            ReturnDocument = ReturnDocument.Before,
            Sort = Builders<TDocument>.Sort.Ascending("_id"),
        };

        while (true)
        {
            var document = await collection.FindOneAndUpdateAsync(filter, update, options, cancellationToken);
            if (document == null)
            {
                return;
            }

            await _hubs.Deliver(document);
        }
    }
}
