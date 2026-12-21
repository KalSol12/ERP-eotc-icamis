using System.Security.Claims;
using EotcIcamis.Core.Abstractions;
using Microsoft.AspNetCore.Http;

namespace EotcIcamis.Infrastructure.Security;

/// <summary>Claim names used by the tokens this system issues.</summary>
public static class AppClaimTypes
{
    public const string ChurchId = "church_id";

    public const string SecurityStamp = "sst";
}

/// <summary>
/// Reads the authenticated caller from the current HTTP request. The church boundary is carried
/// explicitly on the token (Blueprint section 5.1) rather than inferred from the user's home church.
/// </summary>
public sealed class HttpContextCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public HttpContextCurrentUser(IHttpContextAccessor accessor) => _accessor = accessor;

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public Guid? UserId =>
        TryParseGuid(Principal?.FindFirst("sub")?.Value)
        ?? TryParseGuid(Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value);

    public Guid? ChurchId => TryParseGuid(Principal?.FindFirst(AppClaimTypes.ChurchId)?.Value);

    public string? UserName =>
        Principal?.FindFirst("unique_name")?.Value
        ?? Principal?.FindFirst(ClaimTypes.Name)?.Value
        ?? Principal?.Identity?.Name;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    private static Guid? TryParseGuid(string? value) =>
        Guid.TryParse(value, out var parsed) ? parsed : null;
}
