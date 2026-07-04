using AspNetCoreAIMemory.BackgroundJobs;
using AspNetCoreAIMemory.Configuration;
using AspNetCoreAIMemory.Middleware;
using AspNetCoreAIMemory.Services;
using AspNetCoreAIMemory.Storage;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Services.Configure<OpenAIOptions>(builder.Configuration.GetSection(OpenAIOptions.Section));
builder.Services.Configure<RedisOptions>(builder.Configuration.GetSection(RedisOptions.Section));
builder.Services.Configure<PostgreSqlOptions>(builder.Configuration.GetSection(PostgreSqlOptions.Section));

// Storage
builder.Services.AddSingleton<RedisStore>();
builder.Services.AddDbContext<MemoryDbContext>(opts =>
    opts.UseNpgsql(builder.Configuration.GetConnectionString("PostgreSQL")));
builder.Services.AddScoped<VectorStore>();
builder.Services.AddScoped<ConversationRepository>();

// Services
builder.Services.AddScoped<EmbeddingService>();
builder.Services.AddScoped<ConversationService>();
builder.Services.AddScoped<SummaryService>();
builder.Services.AddScoped<MemoryService>();
builder.Services.AddScoped<PromptBuilder>();
builder.Services.AddScoped<MemoryOrchestrator>();
builder.Services.AddSingleton<MemoryMetricsService>();

// Background jobs
builder.Services.AddHostedService<ConversationSummarizationJob>();

// Controllers + Swagger
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Middleware pipeline
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapControllers();

// Auto-migrate PostgreSQL
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MemoryDbContext>();
    await db.Database.EnsureCreatedAsync();
}

await app.RunAsync();