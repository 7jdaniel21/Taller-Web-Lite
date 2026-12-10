using System.Net.Http.Headers;
using System.Security.Claims;

namespace AutoTallerLite.ApiClients;

public static class TallerClaimTypes
{
    public const string JwtAccessToken = "jwt_access_token";
    public const string ClienteId = "cliente_id";
    public const string MecanicoId = "mecanico_id";
}

public sealed class JwtBearerForwardingHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
{
    public const string AutoSelfHost = "self.autotaller.local";

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var httpContext = httpContextAccessor.HttpContext;

        // En modo unificado (MonsterASP.NET Free), resuelve automáticamente el mismo origen HTTP/HTTPS actual.
        if (httpContext is not null &&
            request.RequestUri is not null &&
            string.Equals(request.RequestUri.Host, AutoSelfHost, StringComparison.OrdinalIgnoreCase))
        {
            var req = httpContext.Request;
            var baseActual = $"{req.Scheme}://{req.Host}{req.PathBase.Value?.TrimEnd('/')}/";
            var rutaRelativa = request.RequestUri.PathAndQuery.TrimStart('/');
            request.RequestUri = new Uri(new Uri(baseActual), rutaRelativa);
        }

        if (request.Headers.Authorization is null)
        {
            var token = httpContext?.User.FindFirstValue(TallerClaimTypes.JwtAccessToken);
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        return base.SendAsync(request, cancellationToken);
    }
}
