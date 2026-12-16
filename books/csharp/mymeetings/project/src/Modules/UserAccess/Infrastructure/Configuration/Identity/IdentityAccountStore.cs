using Dapper;
using Microsoft.AspNetCore.Identity;
using Npgsql;

namespace CompanyName.MyMeetings.Modules.UserAccess.Infrastructure.Configuration.Identity;

internal sealed class IdentityAccountStore(string connectionString) :
    IUserPasswordStore<IdentityAccount>,
    IUserSecurityStampStore<IdentityAccount>,
    IUserLockoutStore<IdentityAccount>
{
    private const string AccountQuery = """
        SELECT id, login AS UserName, normalizedlogin AS NormalizedUserName, password AS PasswordHash,
               securitystamp, lockoutend, accessfailedcount, true AS LockoutEnabled, identityversion AS Version
        FROM users.users
        WHERE isactive = true AND
        """;

    public Task<IdentityAccount> FindByIdAsync(string userId, CancellationToken ct) =>
        Guid.TryParse(userId, out var id) ? Find("id = @Id", new { Id = id }, ct) : Task.FromResult<IdentityAccount>(null);

    public Task<IdentityAccount> FindByNameAsync(string normalizedUserName, CancellationToken ct) =>
        Find("normalizedlogin = @Login", new { Login = normalizedUserName }, ct);

    public async Task<IdentityResult> UpdateAsync(IdentityAccount user, CancellationToken ct)
    {
        const string sql = """
            UPDATE users.users
            SET password = @PasswordHash, securitystamp = @SecurityStamp,
                lockoutend = @LockoutEnd, accessfailedcount = @AccessFailedCount, identityversion = identityversion + 1
            WHERE id = @Id AND isactive = true AND identityversion = @Version
            RETURNING identityversion;
            """;
        await using var connection = new NpgsqlConnection(connectionString);
        var version = await connection.QuerySingleOrDefaultAsync<long?>(
            new CommandDefinition(sql, user, cancellationToken: ct));
        if (version is null)
        {
            return IdentityResult.Failed(new IdentityErrorDescriber().ConcurrencyFailure());
        }

        user.Version = version.Value;
        return IdentityResult.Success;
    }

    // Account creation and business-role changes stay with the UserAccess aggregate.
    public Task<IdentityResult> CreateAsync(IdentityAccount user, CancellationToken ct) => throw new NotSupportedException();

    public Task<IdentityResult> DeleteAsync(IdentityAccount user, CancellationToken ct) => throw new NotSupportedException();

    public Task<string> GetUserIdAsync(IdentityAccount user, CancellationToken ct) => Task.FromResult(user.Id.ToString());

    public Task<string> GetUserNameAsync(IdentityAccount user, CancellationToken ct) => Task.FromResult(user.UserName);

    public Task SetUserNameAsync(IdentityAccount user, string userName, CancellationToken ct)
    {
        if (!string.Equals(userName, user.UserName, StringComparison.Ordinal))
        {
            throw new NotSupportedException();
        }

        return Task.CompletedTask;
    }

    public Task<string> GetNormalizedUserNameAsync(IdentityAccount user, CancellationToken ct) =>
        Task.FromResult(user.NormalizedUserName);

    public Task SetNormalizedUserNameAsync(IdentityAccount user, string normalizedName, CancellationToken ct)
    {
        user.NormalizedUserName = normalizedName;
        return Task.CompletedTask;
    }

    public Task<string> GetPasswordHashAsync(IdentityAccount user, CancellationToken ct) => Task.FromResult(user.PasswordHash);

    public Task<bool> HasPasswordAsync(IdentityAccount user, CancellationToken ct) => Task.FromResult(user.PasswordHash is not null);

    public Task SetPasswordHashAsync(IdentityAccount user, string passwordHash, CancellationToken ct)
    {
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    public Task<string> GetSecurityStampAsync(IdentityAccount user, CancellationToken ct) => Task.FromResult(user.SecurityStamp);

    public Task SetSecurityStampAsync(IdentityAccount user, string stamp, CancellationToken ct)
    {
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }

    public Task<DateTimeOffset?> GetLockoutEndDateAsync(IdentityAccount user, CancellationToken ct) => Task.FromResult(user.LockoutEnd);

    public Task SetLockoutEndDateAsync(IdentityAccount user, DateTimeOffset? lockoutEnd, CancellationToken ct)
    {
        user.LockoutEnd = lockoutEnd;
        return Task.CompletedTask;
    }

    public Task<int> IncrementAccessFailedCountAsync(IdentityAccount user, CancellationToken ct) =>
        Task.FromResult(++user.AccessFailedCount);

    public Task ResetAccessFailedCountAsync(IdentityAccount user, CancellationToken ct)
    {
        user.AccessFailedCount = 0;
        return Task.CompletedTask;
    }

    public Task<int> GetAccessFailedCountAsync(IdentityAccount user, CancellationToken ct) => Task.FromResult(user.AccessFailedCount);

    public Task<bool> GetLockoutEnabledAsync(IdentityAccount user, CancellationToken ct) => Task.FromResult(true);

    public Task SetLockoutEnabledAsync(IdentityAccount user, bool enabled, CancellationToken ct)
    {
        if (!enabled)
        {
            throw new NotSupportedException();
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
    }

    private async Task<IdentityAccount> Find(string predicate, object parameters, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        return await connection.QuerySingleOrDefaultAsync<IdentityAccount>(
            new CommandDefinition(AccountQuery + " " + predicate, parameters, cancellationToken: ct));
    }
}
