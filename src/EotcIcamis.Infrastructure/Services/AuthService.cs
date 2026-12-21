using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Primitives;
using EotcIcamis.Identity.Domain;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Services;

/// <summary>The tokens and identity produced by a successful login or refresh.</summary>
public sealed record AuthResult(
    Guid UserId,
    string UserName,
    Guid ChurchId,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken);

/// <summary>
/// Authentication: password verification, church selection, and issue, rotation and revocation of
/// refresh tokens. Access tokens are short-lived and carry no permission claims; refresh tokens are
/// validated server-side and are revocable, which is the mechanism required by Blueprint
/// section 5.4.
/// </summary>
public sealed class AuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly IdentityDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly JwtTokenService _tokens;
    private readonly IClock _clock;
    private readonly IAuditLog _auditLog;

    public AuthService(
        IdentityDbContext db,
        IPasswordHasher passwordHasher,
        JwtTokenService tokens,
        IClock clock,
        IAuditLog auditLog)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokens = tokens;
        _clock = clock;
        _auditLog = auditLog;
    }

    public async Task<Result<AuthResult>> LoginAsync(
        string userName,
        string password,
        Guid? churchId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var normalized = userName.Trim().ToUpperInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.NormalizedUserName == normalized, cancellationToken);

        if (user is null)
        {
            // Deliberately indistinguishable from a bad password.
            return Result.Failure<AuthResult>(Error.Validation("Invalid user name or password."));
        }

        if (!user.IsActive)
        {
            return Result.Failure<AuthResult>(Error.Forbidden("This account has been deactivated."));
        }

        if (user.LockoutEndUtc is { } lockoutEnd && lockoutEnd > _clock.UtcNow)
        {
            return Result.Failure<AuthResult>(Error.Forbidden("This account is temporarily locked."));
        }

        var verification = _passwordHasher.Verify(password, user.PasswordHash);
        if (verification == PasswordVerificationResult.Failed)
        {
            user.FailedAccessCount++;
            if (user.FailedAccessCount >= MaxFailedAttempts)
            {
                user.LockoutEndUtc = _clock.UtcNow.Add(LockoutDuration);
                user.FailedAccessCount = 0;
            }

            await _db.SaveChangesAsync(cancellationToken);
            return Result.Failure<AuthResult>(Error.Validation("Invalid user name or password."));
        }

        // One login account belongs to one church, so there is at most one active membership to read.
        var membership = await _db.UserChurchMemberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.UserId == user.Id && m.IsActive, cancellationToken);

        if (membership is null)
        {
            return Result.Failure<AuthResult>(Error.Forbidden("This user does not belong to any church."));
        }

        if (!await IsLinkedPersonActiveAsync(membership, cancellationToken))
        {
            return Result.Failure<AuthResult>(Error.Forbidden("The person record linked to this account has been deactivated."));
        }

        if (churchId is { } requestedChurchId && requestedChurchId != membership.ChurchId)
        {
            return Result.Failure<AuthResult>(Error.Forbidden("This user is not a member of the requested church."));
        }

        user.FailedAccessCount = 0;
        user.LockoutEndUtc = null;

        var result = await IssueTokensAsync(user, membership.ChurchId, ipAddress, cancellationToken);
        await _auditLog.WriteAsync(
            new AuditRecord("Login", "User", user.Id.ToString(), membership.ChurchId, user.Id, user.UserName, null, null),
            cancellationToken);

        return Result.Success(result);
    }

    public async Task<Result<AuthResult>> RefreshAsync(
        string refreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var hash = JwtTokenService.HashToken(refreshToken);

        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == hash, cancellationToken);
        if (stored is null)
        {
            return Result.Failure<AuthResult>(Error.Forbidden("The refresh token is not valid."));
        }

        if (stored.RevokedAtUtc is not null || stored.ExpiresAtUtc <= _clock.UtcNow)
        {
            return Result.Failure<AuthResult>(Error.Forbidden("The refresh token has expired or been revoked."));
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == stored.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return Result.Failure<AuthResult>(Error.Forbidden("This account is not active."));
        }

        var membership = await _db.UserChurchMemberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.UserId == user.Id && m.IsActive, cancellationToken);

        if (membership is null)
        {
            return Result.Failure<AuthResult>(Error.Forbidden("This user does not belong to any church."));
        }

        if (!await IsLinkedPersonActiveAsync(membership, cancellationToken))
        {
            return Result.Failure<AuthResult>(Error.Forbidden("The person record linked to this account has been deactivated."));
        }

        // Rotate: revoke the presented token and issue a fresh one.
        stored.RevokedAtUtc = _clock.UtcNow;
        stored.RevokedReason = "Rotated";

        var result = await IssueTokensAsync(user, membership.ChurchId, ipAddress, cancellationToken);
        stored.ReplacedByTokenHash = JwtTokenService.HashToken(result.RefreshToken);
        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(result);
    }

    public async Task<Result> LogoutAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = JwtTokenService.HashToken(refreshToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == hash, cancellationToken);

        if (stored is not null && stored.RevokedAtUtc is null)
        {
            stored.RevokedAtUtc = _clock.UtcNow;
            stored.RevokedReason = "Logged out";
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    /// <summary>Revokes every outstanding refresh token for a user, for example on deactivation.</summary>
    public async Task RevokeAllForUserAsync(Guid userId, string reason, CancellationToken cancellationToken = default)
    {
        var tokens = await _db.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAtUtc = _clock.UtcNow;
            token.RevokedReason = reason;
        }

        if (tokens.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// A membership may link the login account to a Person record (Blueprint section 9.1). When it
    /// does, a deactivated person record disables access even though the login account itself is
    /// still active: Person, User and membership carry independent active flags, so all three are
    /// checked. A missing person record fails closed.
    /// </summary>
    private async Task<bool> IsLinkedPersonActiveAsync(
        UserChurchMembership membership,
        CancellationToken cancellationToken)
    {
        if (membership.PersonId is not { } personId)
        {
            return true;
        }

        return await _db.People
            .IgnoreQueryFilters()
            .AnyAsync(
                person => person.Id == personId && person.ChurchId == membership.ChurchId && person.IsActive,
                cancellationToken);
    }

    private async Task<AuthResult> IssueTokensAsync(
        User user,
        Guid churchId,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var (accessToken, expiresAt) = _tokens.CreateAccessToken(user.Id, user.UserName, churchId, user.SecurityStamp);
        var (rawRefreshToken, refreshTokenHash) = JwtTokenService.GenerateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshTokenHash,
            ExpiresAtUtc = _tokens.RefreshTokenExpiry(),
            CreatedAtUtc = _clock.UtcNow,
            CreatedByIp = ipAddress,
        });

        await _db.SaveChangesAsync(cancellationToken);

        return new AuthResult(user.Id, user.UserName, churchId, accessToken, expiresAt, rawRefreshToken);
    }
}
