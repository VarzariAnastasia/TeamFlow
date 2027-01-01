using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using TeamFlow.Api.Auth;
using TeamFlow.Api.Errors;
using TeamFlow.Application.Auth;
using TeamFlow.Application.Comments;
using TeamFlow.Application.Dashboard;
using TeamFlow.Application.Projects;
using TeamFlow.Application.Tasks;
using TeamFlow.Application.Users;
using TeamFlow.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("TeamFlow")
   ?? throw new InvalidOperationException(
      "ConnectionStrings:TeamFlow is not configured. In development, set it with 'dotnet user-secrets'.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<ProjectQueryService>();
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<TaskQueryService>();
builder.Services.AddScoped<CommentService>();
builder.Services.AddScoped<DashboardService>();

builder.Services.AddJwtAuthentication(JwtSettings.From(builder.Configuration));

// AC-API-1. Every endpoint needs a signed-in user unless it is marked [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
   .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// AC-API-6
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy =>
{
   if (builder.Configuration["Cors:FrontendOrigin"] is { Length: > 0 } origin)
   {
      policy.WithOrigins(origin).AllowAnyHeader().AllowAnyMethod();
   }
}));

builder.Services.AddApiErrors();
builder.Services.AddOpenApi();
builder.Services
   .AddControllers()
   .ConfigureApiBehaviorOptions(api => api.InvalidModelStateResponseFactory = InvalidRequest.ToResponse)
   .AddJsonOptions(json =>
   {
      // AC-API-5
      json.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
      json.AllowInputFormatterExceptionMessages = false;
   });

// The OpenAPI description reads these options. Numbers must be numbers, so the generated types say so too.
builder.Services.ConfigureHttpJsonOptions(json =>
{
   json.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
   json.SerializerOptions.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsProduction())
{
   app.UseHsts();
   app.UseHttpsRedirection();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
   // Used to generate the TypeScript types of the web app. Not published outside development (AC-API-1).
   app.MapOpenApi().AllowAnonymous();
}

if (app.Environment.IsDevelopment() && app.Configuration["Seed:Password"] is { Length: > 0 } seedPassword)
{
   await app.Services.PrepareDevelopmentDatabaseAsync(seedPassword);
}

app.Run();
