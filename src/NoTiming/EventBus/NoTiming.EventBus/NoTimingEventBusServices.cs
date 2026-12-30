using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using NC.Serialization.JSON;
using NC.Server.RealtimeChange;
using NoTiming.Application.Contracts;
using NoTiming.Application.Contracts.Access;
using NoTiming.Application.Contracts.Core.Models;
using NoTiming.Application.Contracts.Shared;
using NoTiming.EventBus.Features.Judge;
using NoTiming.EventBus.Features.Witness;
using NoTiming.EventBus.Middlewares;

namespace NoTiming.EventBus;

public static class NoTimingEventBusServices
{
    public static IServiceCollection AddNoTimingEventBus(this IServiceCollection services)
    {
        services
            .AddSignalR(options =>
            {
                options.EnableDetailedErrors = true;
                options.MaximumReceiveMessageSize = 1024 * 1024;
                options.AddFilter<ExceptionHandlingHubFilter>();
            })
            .AddNewtonsoftJsonProtocol(x => x.PayloadSerializerSettings = NJsonSettings.ConfigureServerSerialization());

        services.AddRealtimeChangeEmitter<ParticipationModel>(
            StorageNames.NTS_DATABASE,
            StorageNames.PARTICIPATIONS_COLLECTION
        );

        return services;
    }

    public static void MapNoTimingEventBus(this IEndpointRouteBuilder endpoints, string corsPolicyName)
    {
        endpoints
            .MapRealtimeHub<JudgeRpcHub>(ApplicationConstants.EventBusHub(ApplicationConstants.JUDGE_HUB))
            .RequireCors(corsPolicyName)
            .RequireAuthorization(AccessPolicies.OPERATE_EVENT);
        endpoints
            .MapRealtimeHub<WitnessRpcHub>(ApplicationConstants.EventBusHub(ApplicationConstants.WITNESS_HUB))
            .RequireCors(corsPolicyName);
    }
}
