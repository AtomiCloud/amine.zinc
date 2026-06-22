using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace Amine.Zinc.Auth;

public sealed record CurrentUser(string Id)
{
  public const string DevUserId = "dev-user";

  public static CurrentUser FromClaimsPrincipal(ClaimsPrincipal user)
  {
    var subject = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
    return new CurrentUser(string.IsNullOrWhiteSpace(subject) ? DevUserId : subject);
  }

  public static CurrentUser FromRequest(HttpRequest request)
  {
    var authHeader = request.Headers.Authorization.ToString();
    if (!authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
    {
      return new CurrentUser(DevUserId);
    }

    var token = authHeader["Bearer ".Length..].Trim();
    var subject = TryReadSubjectFromJwt(token);
    return new CurrentUser(string.IsNullOrWhiteSpace(subject) ? DevUserId : subject);
  }

  private static string? TryReadSubjectFromJwt(string token)
  {
    var parts = token.Split('.');
    if (parts.Length < 2)
    {
      return null;
    }

    try
    {
      var payload = parts[1].Replace('-', '+').Replace('_', '/');
      payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
      var json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));
      using var document = JsonDocument.Parse(json);
      return document.RootElement.TryGetProperty("sub", out var sub) ? sub.GetString() : null;
    }
    catch
    {
      return null;
    }
  }
}
