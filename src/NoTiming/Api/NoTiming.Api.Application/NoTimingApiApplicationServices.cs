using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NC.Application.Authentication.User;
using NC.Server.ClientIdentity;
using NC.Storage;
using NoTiming.Api.Application.Features.Access;
using NoTiming.Api.Application.Features.ManageUserRoles;
using NoTiming.Api.Application.Features.Participations;
using NoTiming.Api.Application.Features.Snapshots;
using NoTiming.Api.Application.Features.TrackRecords;
using NoTiming.Api.Application.Features.Ui.Authorization;
using NoTiming.Api.Application.Mongo.Mapping;
using NoTiming.Api.Application.Mongo.Repositories;

namespace NoTiming.Api.Application;

public static class NoTimingApiApplicationServices
{
    public static IServiceCollection AddNoTimingApiApplication(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddMongoStorageRepositories(configuration);
        services.AddNRequestClientIdentity();
        services.AddSingleton<IReceiveSnapshotAccessPolicy, MongoUiReceiveAccessPolicy>();
        services.AddSingleton<IEventAccess, EventAccess>();
        services.AddSingleton<UserRoleService>();
        services.AddSingleton<EventWriteLocks>();
        services.AddScoped<ParticipationApiService>();
        services.AddScoped<SnapshotApiService>();
        services.AddScoped<TrackRecordService>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddHostedService<NoTiming.Api.Application.Event.EventFinalizationJob>();

        return services;
    }

    static void AddMongoStorageRepositories(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration["MONGO_CONNECTION_STRING"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ApplicationException(
                "MongoDB connection string is missing. Set MONGO_CONNECTION_STRING in configuration or user secrets."
            );
        }

        var builder = new NStorageBuilder(services, configuration);
        builder.AddMongoStorage(connectionString, Assembly.GetExecutingAssembly());
        ParticipationReferenceMapping.Register();
    }
}
