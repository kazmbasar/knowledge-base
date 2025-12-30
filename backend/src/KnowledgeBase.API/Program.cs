using KnowledgeBase.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS for frontend
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Configuration
var ollamaBaseUrl = builder.Configuration.GetValue<string>("Ollama:BaseUrl") ?? "http://localhost:11434";
var embeddingModel = builder.Configuration.GetValue<string>("Ollama:EmbeddingModel") ?? "nomic-embed-text";
var groqApiKey = builder.Configuration.GetValue<string>("Groq:ApiKey") ?? "";
var groqModel = builder.Configuration.GetValue<string>("Groq:Model") ?? "llama-3.3-70b-versatile";
var connectionString = builder.Configuration.GetValue<string>("VectorStore:ConnectionString") ?? "Data Source=knowledge_base.db";

// Add Infrastructure services
builder.Services.AddInfrastructure(ollamaBaseUrl, embeddingModel, groqApiKey, groqModel, connectionString);

var app = builder.Build();

// Initialize database
await app.Services.InitializeDatabaseAsync();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthorization();
app.MapControllers();

Console.WriteLine("==============================================");
Console.WriteLine("  Knowledge Base API Started");
Console.WriteLine("  Swagger: http://localhost:5000/swagger");
Console.WriteLine($"  Chat: Groq ({groqModel})");
Console.WriteLine($"  Embeddings: Ollama ({embeddingModel})");
Console.WriteLine("==============================================");

app.Run();
