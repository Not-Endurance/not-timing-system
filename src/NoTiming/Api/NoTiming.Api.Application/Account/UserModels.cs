using NC.Server.Authentication;
using NoTiming.Application.Contracts.Account;
using NoTiming.Application.Contracts.Setup.Models;
using NoTiming.Domain.Setup.Aggregates;

namespace NoTiming.Api.Application.Account;

/// <summary>The directory's view of a user, in the shape Judge reads.</summary>
public static class UserModels
{
    public static UserModel From(AuthenticatedUser<NoTimingProfile> user)
    {
        // Mapped from the entity, so the model carries the version Judge checks when it reads it.
        var entity = new User(
            user.Email ?? string.Empty,
            user.Name,
            user.Roles,
            user.Id,
            user.GivenName,
            user.MiddleName,
            user.Surname,
            user.Profile.CountryIsoCode,
            user.Profile.Club,
            user.Profile.FeiId,
            user.DisplayName
        );
        return UserModel.From(entity);
    }
}
