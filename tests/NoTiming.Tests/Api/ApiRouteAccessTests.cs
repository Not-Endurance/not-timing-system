using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using NoTiming.Api;

namespace NoTiming.Tests.Api;

/// <summary>
/// The routes that anyone may call. Every other route needs a signed-in user, so this list is the whole public surface of the
/// controllers. Adding a route to it makes its data public.
/// </summary>
public sealed class ApiRouteAccessTests
{
    static readonly string[] PublicRoutes =
    [
        "GET countries",
        "GET event",
        "GET event/active",
        "GET event/past",
        "GET event/{id:int}",
        "GET officials",
        "GET officials/{id:int}",
        "GET participations",
        "GET participations/{id:int}",
        "GET rankings",
        "GET rankings/{id:int}",
    ];

    static IEnumerable<MethodInfo> Actions =>
        typeof(NoTimingApiServices)
            .Assembly.GetTypes()
            .Where(x => !x.IsAbstract && x.IsAssignableTo(typeof(ControllerBase)))
            .SelectMany(x => x.GetMethods(BindingFlags.Instance | BindingFlags.Public))
            .Where(x => x.GetCustomAttributes<HttpMethodAttribute>().Any());

    [Fact]
    public void Routes_WhenAnonymousIsAllowed_ShouldBeOnlyThePublicReads()
    {
        var routes = Actions
            .Where(x =>
                x.GetCustomAttribute<AllowAnonymousAttribute>() != null
                || x.DeclaringType!.GetCustomAttribute<AllowAnonymousAttribute>() != null
            )
            .SelectMany(x => x.GetCustomAttributes<HttpMethodAttribute>())
            .Select(x => $"{x.HttpMethods.Single()} {x.Template}")
            .Order(StringComparer.Ordinal);

        Assert.Equal(PublicRoutes.Order(StringComparer.Ordinal), routes);
    }
}
