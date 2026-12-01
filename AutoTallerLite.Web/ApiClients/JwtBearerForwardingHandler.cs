using System.Net.Http.Headers;
using System.Security.Claims;

namespace AutoTallerLite.ApiClients;

public static class TallerClaimTypes
{
    public const string JwtAccessToken = "jwt_access_token";
}

public sealed class JwtBearerForwardingHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Headers.Authorization is null)
        {
            var token = httpContextAccessor.HttpContext?.User.FindFirstValue(TallerClaimTypes.JwtAccessToken);
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return base.SendAsync(request, cancellationToken);
    }
}

