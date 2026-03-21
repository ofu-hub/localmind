using LocalMind.Api.Composition;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    {
        Title = "LocalMind API",
        Version = "v1",
        Description = "LocalMind backend API for document upload, indexing, and RAG workflows."
    });
});
builder.Services.AddLocalMindModules();
builder.Services.AddLocalMindInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "LocalMind API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "LocalMind API Docs";
    });

    app.MapGet("/swagger", () => Results.Redirect("/swagger/index.html"));
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Ok(new
{
    service = "LocalMind API",
    status = "ready",
    environment = app.Environment.EnvironmentName
}));

app.Run();

public partial class Program;