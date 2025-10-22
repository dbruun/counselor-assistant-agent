using AzureAIFoundryChat.Services;
using AzureAIFoundryChat.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Add SignalR
builder.Services.AddSignalR();

// Add Azure AI Foundry service
builder.Services.AddScoped<IAzureAIFoundryService, AzureAIFoundryService>();

// Add CORS for frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "https://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Use CORS
app.UseCors("AllowFrontend");

app.UseAuthorization();

// Serve static files for the frontend
app.UseStaticFiles();

app.MapControllers();

// Map SignalR hub
app.MapHub<ChatHub>("/chatHub");

// Serve the frontend
app.MapFallbackToFile("index.html");

app.Run();
