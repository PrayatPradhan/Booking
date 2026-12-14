var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.MapGet("/", () => "Ticketing API");

app.Run();

// Makes the entry point visible to WebApplicationFactory in integration tests (later commits).
public partial class Program;
