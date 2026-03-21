using LocalMind.Api.Composition;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddControllers();
builder.Services.AddLocalMindModules();
builder.Services.AddLocalMindInfrastructure(builder.Configuration);

var app = builder.Build();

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
