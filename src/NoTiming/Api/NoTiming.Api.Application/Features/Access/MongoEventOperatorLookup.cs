using System.Linq.Expressions;
using MongoDB.Driver;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Mongo;
using NoTiming.Application.Contracts.Setup.Models;
using CoreOperatorModel = NoTiming.Application.Contracts.Core.Models.OperatorModel;

namespace NoTiming.Api.Application.Features.Access;

/// <summary>An event keeps the id of its setup when it starts, so one event id finds both.</summary>
internal sealed class MongoEventOperatorLookup : IEventOperatorLookup
{
    readonly IMongoContext _context;

    public MongoEventOperatorLookup(IMongoContext context)
    {
        _context = context;
    }

    public Task<bool> IsOperator(int userId, int eventId)
    {
        return Any(
            x => x.EventId == eventId && x.UserId == userId,
            x => x.Id == eventId && x.Operators.Any(y => y.User.Id == userId)
        );
    }

    public Task<bool> IsOperatorOfAny(int userId)
    {
        return Any(x => x.UserId == userId, x => x.Operators.Any(y => y.User.Id == userId));
    }

    async Task<bool> Any(
        Expression<Func<CoreOperatorModel, bool>> started,
        Expression<Func<ConfigureEventModel, bool>> setup
    )
    {
        var database = _context.Client.GetDatabase(MongoConstants.NTS_DATABASE);
        return await database
                .GetCollection<CoreOperatorModel>(MongoConstants.OPERATORS_COLLECTION)
                .Find(started)
                .AnyAsync()
            || await database
                .GetCollection<ConfigureEventModel>(MongoConstants.CONFIGURE_EVENTS_COLLECTION)
                .Find(setup)
                .AnyAsync();
    }
}
