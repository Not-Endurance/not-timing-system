using Microsoft.AspNetCore.Identity;
using NC.Server.Authentication.Identity;
using NC.Server.Authentication.Passkeys;

namespace NC.Server.Tests.Authentication.Fakes;

/// <summary>
/// Holds users the way the store does: a change works on a copy, and the copy reaches the store only through an update.
/// A passkey change that is never updated is therefore lost, as it would be in production.
/// </summary>
internal sealed class FakeIdentityUsers : IIdentityUserRepository
{
    readonly Dictionary<int, IdentityUserDocument> _stored = [];

    public FakeIdentityUsers(params IdentityUserDocument[] users)
    {
        foreach (var user in users)
        {
            _stored[user.Id] = Copy(user);
        }
    }

    /// <summary>When true, every update fails as if another request changed the user first.</summary>
    public bool FailUpdates { get; set; }

    public IdentityUserDocument Stored(int userId)
    {
        return _stored[userId];
    }

    public Task<List<IdentityUserDocument>> FindAllByEmail(string normalizedEmail, CancellationToken cancellationToken)
    {
        List<IdentityUserDocument> matches =
        [
            .. _stored
                .Values.Where(x => string.Equals(x.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
                .Select(Copy),
        ];
        return Task.FromResult(matches);
    }

    public Task<IdentityUserDocument> CreateProvedUser(
        string email,
        string givenName,
        string surname,
        MongoDB.Bson.BsonDocument? profile,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        throw new NotSupportedException();
    }

    public Task<List<IdentityUserDocument>> FindAll(CancellationToken cancellationToken)
    {
        return Task.FromResult(_stored.Values.Select(Copy).ToList());
    }

    public Task UpdateProfile(
        int userId,
        string givenName,
        string? middleName,
        string surname,
        MongoDB.Bson.BsonDocument profile,
        CancellationToken cancellationToken
    )
    {
        throw new NotSupportedException();
    }

    public Task<IdentityUserDocument?> FindByUserId(int userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(_stored.TryGetValue(userId, out var user) ? Copy(user) : null);
    }

    public Task<IdentityResult> Change(
        int userId,
        Func<IdentityUserDocument, Task<IdentityResult>> change,
        CancellationToken cancellationToken = default
    )
    {
        return _stored.TryGetValue(userId, out var user)
            ? change(Copy(user))
            : Task.FromResult(IdentityResult.Failed(new IdentityError { Code = "UserNotFound" }));
    }

    public Task<IdentityResult> UpdateAsync(IdentityUserDocument user, CancellationToken cancellationToken)
    {
        if (FailUpdates)
        {
            return Task.FromResult(IdentityResult.Failed());
        }

        _stored[user.Id] = Copy(user);
        return Task.FromResult(IdentityResult.Success);
    }

    public Task<IdentityResult> UpdateRoles(
        IdentityUserDocument user,
        string[] roles,
        CancellationToken cancellationToken
    )
    {
        if (FailUpdates)
        {
            return Task.FromResult(IdentityResult.Failed());
        }

        _stored[user.Id].Roles = roles;
        return Task.FromResult(IdentityResult.Success);
    }

    public Task AddOrUpdatePasskeyAsync(
        IdentityUserDocument user,
        UserPasskeyInfo passkey,
        CancellationToken cancellationToken
    )
    {
        user.Passkeys ??= [];
        user.Passkeys.RemoveAll(x => x.CredentialId.AsSpan().SequenceEqual(passkey.CredentialId));
        user.Passkeys.Add(
            new IdentityPasskeyDocument
            {
                CredentialId = passkey.CredentialId,
                PublicKey = passkey.PublicKey,
                Name = passkey.Name,
                CreatedAtUtc = passkey.CreatedAt.UtcDateTime,
            }
        );
        return Task.CompletedTask;
    }

    public Task SetPasskeyLastUsed(
        IdentityUserDocument user,
        byte[] credentialId,
        DateTimeOffset usedAt,
        CancellationToken cancellationToken
    )
    {
        var passkey = user.Passkeys?.Find(x => x.CredentialId.AsSpan().SequenceEqual(credentialId));
        if (passkey is not null)
        {
            passkey.LastUsedAtUtc = usedAt.UtcDateTime;
        }

        return Task.CompletedTask;
    }

    public Task<bool> RemovePasskey(int userId, byte[] credentialId, CancellationToken cancellationToken = default)
    {
        var passkeys = _stored[userId].Passkeys ?? [];
        var index = passkeys.FindIndex(x => x.CredentialId.AsSpan().SequenceEqual(credentialId));
        if (index < 0)
        {
            return Task.FromResult(false);
        }

        passkeys.RemoveAt(index);
        return Task.FromResult(true);
    }

    public Task<bool> RenamePasskey(
        int userId,
        byte[] credentialId,
        string name,
        CancellationToken cancellationToken = default
    )
    {
        var passkey = _stored[userId].Passkeys?.Find(x => x.CredentialId.AsSpan().SequenceEqual(credentialId));
        if (passkey is null)
        {
            return Task.FromResult(false);
        }

        passkey.Name = name;
        return Task.FromResult(true);
    }

    static IdentityUserDocument Copy(IdentityUserDocument user)
    {
        return new IdentityUserDocument
        {
            Id = user.Id,
            Email = user.Email,
            ProvedAtUtc = user.ProvedAtUtc,
            UserHandle = user.UserHandle,
            SecurityStamp = user.SecurityStamp,
            ConcurrencyStamp = user.ConcurrencyStamp,
            Name = user.Name,
            DisplayName = user.DisplayName,
            GivenName = user.GivenName,
            MiddleName = user.MiddleName,
            Surname = user.Surname,
            Profile = user.Profile,
            Roles = user.Roles,
            Passkeys = user
                .Passkeys?.Select(x => new IdentityPasskeyDocument
                {
                    CredentialId = x.CredentialId,
                    PublicKey = x.PublicKey,
                    Name = x.Name,
                    CreatedAtUtc = x.CreatedAtUtc,
                    LastUsedAtUtc = x.LastUsedAtUtc,
                })
                .ToList(),
        };
    }
}
