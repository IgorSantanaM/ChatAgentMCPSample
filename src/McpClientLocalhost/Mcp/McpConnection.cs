using McpClientLocalhost.Configuration;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;

namespace McpClientLocalhost.Mcp
{
    public class McpConnection(HttpClient httpClient,
        IOptions<McpOptions> options,
        ILogger<McpConnection> logger) : IMcpConnection
    {
        McpClient? _client;
        readonly SemaphoreSlim _connectionLock = new(1, 1);
        
        bool _disposed;

        public McpClient? Client => _client ?? throw new InvalidOperationException("Connection not established.");

        public bool IsConnected => _client is not null;


        public async Task EnsureConnectedAsync(CancellationToken cancellationToken = default)
        {
            if (_client is not null)
                return;

            await _connectionLock.WaitAsync(cancellationToken);

            try
            {
                logger.LogInformation("Connecting to MCP server at {BaseUrl}", options.Value.BaseUrl);

                var transport = new HttpClientTransport(
                    new HttpClientTransportOptions
                    {
                        Endpoint = new Uri(options.Value.BaseUrl),
                        Name = "McpClient"
                    });

                _client = await McpClient.CreateAsync(transport, cancellationToken: cancellationToken);

                logger.LogInformation("Succesfully connected to MCP server at {BaseUrl}", options.Value.BaseUrl);
            }
            catch (HttpRequestException httpEx)
            {
                logger.LogError(httpEx,
                    "HTTP error connecting to MCP server at {BaseUrl}: {Message}", options.Value.BaseUrl, httpEx.Message);
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Unexpected error connecting to MCP server at {BaseUrl}: {Message}", options.Value.BaseUrl, ex.Message);
                throw;

            }
            finally
            {
                _connectionLock.Release();
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;

            _disposed = true;

            if(_client is not null)
            {
                await _client.DisposeAsync();
                _client = null; 
            }

            _connectionLock.Dispose();
        }
    }
}
