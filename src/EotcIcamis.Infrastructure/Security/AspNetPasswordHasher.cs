using EotcIcamis.Core.Abstractions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using CorePasswordVerificationResult = EotcIcamis.Core.Abstractions.PasswordVerificationResult;
using IdentityPasswordVerificationResult = Microsoft.AspNetCore.Identity.PasswordVerificationResult;

namespace EotcIcamis.Infrastructure.Security;

/// <summary>
/// Adapts the ASP.NET Core Identity password hasher to the Core abstraction (Blueprint section 2:
/// ASP.NET Identity is retained). The full Identity user/role store is deliberately not used,
/// because the RBAC model is database-managed and page/action based.
/// </summary>
public sealed class AspNetPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<object> _inner = new(Options.Create(new PasswordHasherOptions()));

    private static readonly object User = new();

    public string Hash(string password) => _inner.HashPassword(User, password);

    public CorePasswordVerificationResult Verify(string password, string passwordHash)
    {
        var result = _inner.VerifyHashedPassword(User, passwordHash, password);
        return result switch
        {
            IdentityPasswordVerificationResult.SuccessRehashNeeded =>
                CorePasswordVerificationResult.SuccessRehashNeeded,
            IdentityPasswordVerificationResult.Success =>
                CorePasswordVerificationResult.Success,
            _ => CorePasswordVerificationResult.Failed,
        };
    }
}
