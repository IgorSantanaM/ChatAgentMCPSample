using McpClientLocalhost.Configuration;
using Microsoft.Identity.Client;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;

namespace McpClientLocalhost.Mcp
{
    public class McpAuthenticationHandler : DelegatingHandler
    {
        private readonly EntraOptions _entraOptions;


        private readonly McpOptions _mcpOptions;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<McpAuthenticationHandler> _logger;
        private IConfidentialClientApplication? _app;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public McpAuthenticationHandler(EntraOptions entraOptions, McpOptions mcpOptions, IHttpContextAccessor httpContextAccessor, ILogger<McpAuthenticationHandler> logger)
        {
            _entraOptions = entraOptions;
            _mcpOptions = mcpOptions;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            try
            {
                var userToken = GetUserToken();
                if (string.IsNullOrEmpty(userToken))
                    throw new InvalidOperationException("No valid user token found in HttpContext");

                var app = await GetOrCreateAppAsync();

                var userAssertion = new UserAssertion(userToken);
                var result = await app.AcquireTokenOnBehalfOf([_mcpOptions.Scope],
                                userAssertion)
                            .ExecuteAsync(cancellationToken);


                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", result.AccessToken);

            }
            catch (MsalException ex)
            {
                _logger.LogError(ex, "MSAL error during OBO toen exchange: {Message}", ex.Message);
                throw new InvalidOperationException($"Token Exchange failed {ex.ErrorCode}", ex);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during OBO token acquisition");
                throw new InvalidOperationException("Unexpected error acquiring token for MCP server");
            }

            var response = await base.SendAsync(request, cancellationToken);

            if(!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("MCP server returned {StatusCode} for {Method} {Uri}",
                    (int)response.StatusCode, request.Method, request.RequestUri);
            }

            return response;
        }

        private async Task<IConfidentialClientApplication> GetOrCreateAppAsync()
        {
            if (_app is not null)
                return _app;
            await _lock.WaitAsync();
            try
            {
                _app = ConfidentialClientApplicationBuilder.Create(_entraOptions.ClientId)
                    .WithClientSecret(_entraOptions.ClientSecret)
                    .WithAuthority(AzureCloudInstance.AzurePublic, _entraOptions.TenantId)
                    .Build();

                return _app;
            }
            finally
            {
                _lock.Release();
            }
        }

        private string? GetUserToken()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext is null)
                return null;

            if (httpContext.User.Identity?.IsAuthenticated != true)
                return null;
            var authHeader = httpContext.Request.Headers.Authorization.ToString();

            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer"))
                return null;

            return authHeader["Bearer".Length..].Trim();
        }
    }
}
