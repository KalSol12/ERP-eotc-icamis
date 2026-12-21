namespace EotcIcamis.Core.Abstractions;

/// <summary>
/// Password hashing. Declared here so that the Identity module and its application services do
/// not depend on a concrete hashing library; the adapter lives in Infrastructure and is backed by
/// the ASP.NET Core Identity hasher (Blueprint section 2: ASP.NET Identity is retained).
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);

    PasswordVerificationResult Verify(string password, string passwordHash);
}

/// <summary>Mirror of the ASP.NET Core Identity verification outcome.</summary>
public enum PasswordVerificationResult
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2,
}
