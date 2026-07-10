using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Web;
using StreamableHTTPMcpSample.Configuration;
using StreamableHTTPMcpSample.Storage;
using StreamableHTTPMcpSample.Tools;

var builder = WebApplication.CreateBuilder(args);


builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));
builder.Services.AddSingleton<StorageClient>();
builder.Services.AddSingleton<TodoListTools>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpToolsScope", policy =>
         policy.RequireScope("mcp.tools").RequireAuthenticatedUser());
});

builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<TodoListTools>();

var app = builder.Build();

var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
app.Urls.Add($"http://+{port}");

app.UseAuthentication();
app.UseAuthorization();
app.MapMcp("/mcp").RequireAuthorization(policyNames: "McpToolsScope");

app.Run();