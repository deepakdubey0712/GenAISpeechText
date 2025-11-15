using Microsoft.EntityFrameworkCore;
using SpeechToTextApi.Data;
using SpeechToTextApi.Interfaces;
using SpeechToTextApi.Repositories;
using SpeechToTextApi.Services;
using SpeechToTextApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers(); // Add MVC controllers support
builder.Services.AddEndpointsApiExplorer(); // Add API explorer for Swagger
builder.Services.AddSwaggerGen(); // Add Swagger generation

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Configure Entity Framework with PostgreSQL
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register application services
builder.Services.AddScoped<ITranscriptionRepository, TranscriptionRepository>();

// Configure Azure Speech Service
var speechKey = builder.Configuration["AzureSpeech:Key"] ?? throw new InvalidOperationException("Azure Speech key not configured");
var speechRegion = builder.Configuration["AzureSpeech:Region"] ?? throw new InvalidOperationException("Azure Speech region not configured");
builder.Services.AddSingleton<SpeechService>(provider => 
    new SpeechService(speechKey, speechRegion, provider.GetRequiredService<ILogger<SpeechService>>()));

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseCors("AllowAngular");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(); // Enable Swagger JSON endpoint
    app.UseSwaggerUI(); // Enable Swagger UI
}

app.UseHttpsRedirection(); // Redirect HTTP to HTTPS
app.MapControllers(); // Map controller routes

app.Run();
