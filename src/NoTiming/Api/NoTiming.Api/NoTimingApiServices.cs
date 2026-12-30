using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using NC.Server.Authentication.Interface;
using NoTiming.Api.Access;
using NoTiming.Api.Application.Telemetry;
using NoTiming.Api.Errors;
using NoTiming.Application.Contracts.Access;

namespace NoTiming.Api;

public static class NoTimingApiServices
{
    public static IServiceCollection AddNoTimingApi(this IServiceCollection services)
    {
        services.AddSingleton<ITelemetryService, TelemetryService>();
        services.AddControllers(options => options.Filters.Add<ApiExceptionFilter>());
        services.AddScoped<IAuthorizationHandler, StaffHandler>();
        services.AddScoped<IAuthorizationHandler, OperateEventHandler>();
        services.AddScoped<IAuthorizationHandler, RecordVetGateHandler>();
        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                AccessPolicies.MANAGE_USER_ROLES,
                policy => policy.RequireAuthenticatedUser().RequireRole(UserRoleHierarchy.AtLeast(UserRoles.OWNER))
            );
            options.AddPolicy(
                AccessPolicies.MANAGER,
                policy => policy.RequireAuthenticatedUser().RequireRole(UserRoleHierarchy.AtLeast(UserRoles.MANAGER))
            );
            options.AddPolicy(
                AccessPolicies.STAFF,
                policy => policy.RequireAuthenticatedUser().AddRequirements(new StaffRequirement())
            );
            options.AddPolicy(
                AccessPolicies.OPERATE_EVENT,
                policy => policy.RequireAuthenticatedUser().AddRequirements(new OperateEventRequirement())
            );
            options.AddPolicy(
                AccessPolicies.RECORD_VET_GATE,
                policy => policy.RequireAuthenticatedUser().AddRequirements(new RecordVetGateRequirement())
            );
        });

        return services;
    }

    /// <summary>
    /// Maps the REST routes closed: a route needs a signed-in user unless its action allows anonymous callers, and an action
    /// that needs more names its policy. Every write is also guarded against requests from other sites.
    /// </summary>
    public static void MapNoTimingApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers().RequireAuthorization().GuardStateChanges();
    }
}
