using ChatApp.Repositories;
using ChatApp.Services;
using ChatApp.Settings;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDB"));
builder.Services.Configure<McpServerSettings>(builder.Configuration.GetSection("McpServer"));
builder.Services.Configure<AiSettings>(builder.Configuration.GetSection("AI"));

builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var settings = builder.Configuration.GetSection("MongoDB").Get<MongoDbSettings>()!;
    return new MongoClient(settings.ConnectionString);
});

builder.Services.AddHttpClient("Mcp", (sp, client) =>
{
    var baseUrl = sp.GetRequiredService<IOptions<McpServerSettings>>().Value.BaseUrl?.Trim();
    if (string.IsNullOrEmpty(baseUrl))
        baseUrl = "http://localhost:5084";
    if (!baseUrl.EndsWith('/'))
        baseUrl += "/";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromMinutes(2);
});

builder.Services.AddSingleton<McpStdioSession>();

builder.Services.AddSingleton<ThreadRepository>();
builder.Services.AddSingleton<MessageRepository>();
builder.Services.AddScoped<ThreadService>();
builder.Services.AddScoped<MessageService>();
builder.Services.AddScoped<McpService>();
builder.Services.AddScoped<AiService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers();

var app = builder.Build();

app.UseCors("AllowAngular");
app.MapControllers();

app.Run();
