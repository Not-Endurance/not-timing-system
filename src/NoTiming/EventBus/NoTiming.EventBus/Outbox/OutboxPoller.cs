using MongoDB.Driver;
using NC.Application.RPC.Changes;
using NC.Storage.Mongo;
using NoTiming.Application.Contracts.Shared;

namespace NoTiming.EventBus.Outbox;

/// <summary>
/// Sends the pending notices that documents hold. A document's whole list is taken off it in the same atomic step
/// that reads it, before anything is sent. A write that lands while those notices are being sent adds its own entry,
/// which the next tick takes.
/// </summary>
internal sealed class OutboxPoller<TDocument, TEvent> : BackgroundService
    where TDocument : class, IOutbox<TEvent>
    where TEvent : ChangeNotice
{
    const string PENDING_NOTICES = "PendingNotices";
    static readonly TimeSpan INTERVAL = TimeSpan.FromSeconds(1);

    readonly string _collection;
    readonly string _database;
    readonly ILogger<OutboxPoller<TDocument, TEvent>> _logger;
    readonly IMongoContext _mongo;
    readonly Func<int, TEvent, Task> _publish;

    public OutboxPoller(
        IMongoContext mongo,
        string database,
        string collection,
        Func<int, TEvent, Task> publish,
        ILogger<OutboxPoller<TDocument, TEvent>> logger
    )
    {
        _mongo = mongo;
        _database = database;
        _collection = collection;
        _publish = publish;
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
        var update = Builders<TDocument>.Update.Set(PENDING_NOTICES, Array.Empty<PendingNotice>());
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

            foreach (var pending in document.PendingNotices)
            {
                await _publish(document.EventId, document.ToEvent(pending));
            }
        }
    }
}
