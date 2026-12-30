using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.OData;
using NC.Storage.Mongo;
using NoTiming.Api.Application.Logging;
using NoTiming.Api.Application.Telemetry;

namespace NoTiming.Api.Base;

public abstract class CrudControllerBase<T> : ApiControllerBase
    where T : class
{
    readonly IMongoRepository<T> _repository;

    public CrudControllerBase(
        IFunctionLogger<CrudControllerBase<T>> logger,
        IMongoRepository<T> repository,
        ITelemetryService telemetry
    )
        : base(logger, telemetry)
    {
        _repository = repository;
    }

    protected IMongoRepository<T> Repository => _repository;

    /// <summary>Whether the caller may write the items in a request body. A route's own policy is checked before this.</summary>
    protected virtual Task<bool> CanWrite(IReadOnlyCollection<T> items)
    {
        return Task.FromResult(true);
    }

    /// <summary>
    /// What the caller may read of the items. It runs after the request's filter, which can only name fields of the item
    /// itself, never of an item nested in it.
    /// </summary>
    protected virtual Task<IEnumerable<T>> LimitToCaller(IEnumerable<T> items)
    {
        return Task.FromResult(items);
    }

    protected async Task<IActionResult> CreateCore(HttpRequest request)
    {
        var payload = await ReadBody<T>(request);
        if (!await CanWrite([payload]))
        {
            return Forbidden();
        }

        await _repository.Create(payload);
        return Ok();
    }

    protected async Task<IActionResult> ReadCore(int id)
    {
        var item = await _repository.Read(id);
        return Ok(item == null ? null : (await LimitToCaller([item])).Single());
    }

    protected async Task<IActionResult> ReadManyCore(HttpRequest request)
    {
        if (!request.QueryString.HasValue)
        {
            return Ok(await LimitToCaller(await _repository.ReadMany() ?? []));
        }

        if (!TryCreateOptions(request, out var options, out var badRequest))
        {
            return badRequest;
        }

        return Ok(await LimitToCaller(await _repository.ReadMany(options) ?? []));
    }

    protected async Task<IActionResult> UpdateCore(HttpRequest request)
    {
        var payload = await ReadBody<T>(request);
        if (!await CanWrite([payload]))
        {
            return Forbidden();
        }

        await _repository.Update(payload);
        return Ok();
    }

    protected virtual async Task<IActionResult> DeleteCore(int id)
    {
        await _repository.Delete(id);
        return Ok();
    }

    protected async Task<IActionResult> DeleteManyCore(HttpRequest request)
    {
        var payload = await ReadBody<T[]>(request);
        if (!await CanWrite(payload))
        {
            return Forbidden();
        }

        await _repository.DeleteMany(payload);
        return Ok();
    }

    static bool TryCreateOptions(HttpRequest request, out ODataQueryOptions<T> options, out IActionResult badRequest)
    {
        try
        {
            options = ODataQueryOptionsFactory.Create<T>(request);
            badRequest = default!;
            return true;
        }
        catch (Exception ex) when (IsODataQueryException(ex))
        {
            options = default!;
            badRequest = new BadRequestObjectResult(ex.Message);
            return false;
        }
    }

    static bool IsODataQueryException(Exception exception)
    {
        return exception is ODataException or ArgumentException or InvalidOperationException;
    }
}
