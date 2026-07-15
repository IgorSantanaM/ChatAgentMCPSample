using McpClientLocalhost.Endpoints;
using McpClientLocalhost.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using McpClientLocalhost.Configuration;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(opt =>
{
    opt.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;

    opt.KnownIPNetworks.Clear();
    opt.KnownProxies.Clear();
});


builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(opt =>
    {
        var entraOptions = builder.Configuration.GetSection(EntraOptions.SectionName).Get<EntraOptions>()!;
        opt.TokenValidationParameters.ValidateAudience = true;
        opt.TokenValidationParameters.ValidateIssuer = true;
        opt.TokenValidationParameters.ValidAudience = entraOptions.Audience;
    }, opt =>
    {
        var entraOptions = builder.Configuration.GetSection(EntraOptions.SectionName).Get<EntraOptions>()!;
        opt.Instance = "https://login.microsoftonline.com/";
        opt.TenantId = entraOptions.TenantId;
        opt.ClientId = entraOptions.ClientId;
        opt.ClientSecret = entraOptions.ClientSecret;   
    });

builder.Services.AddAuthorization(opt =>
{
    opt.AddPolicy("RequireAuthenticatedUser",
        policy => policy.RequireAuthenticatedUser());
});

builder.Services.AddMcpClientInfrastructure(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddProblemDetails();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseForwardedHeaders();

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapChatEndpoints();

app.Run();