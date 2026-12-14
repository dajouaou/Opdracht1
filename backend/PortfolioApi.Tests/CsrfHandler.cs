using System.Net.Http.Json;

namespace PortfolioApi.Tests;

// voegt bij schrijvende verzoeken automatisch het CSRF-token toe
public class CsrfHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get)
        {
            var tokenRequest = new HttpRequestMessage(
                HttpMethod.Get, new Uri(request.RequestUri!, "/api/auth/csrf"));

            using var tokenResponse = await base.SendAsync(tokenRequest, cancellationToken);
            tokenResponse.EnsureSuccessStatusCode();

            var data = await tokenResponse.Content
                .ReadFromJsonAsync<CsrfAntwoord>(cancellationToken);
            request.Headers.Add("X-XSRF-TOKEN", data!.Token);
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private record CsrfAntwoord(string Token);
}