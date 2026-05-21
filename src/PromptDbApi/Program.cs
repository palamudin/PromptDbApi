var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/health", () => Results.Text("ok"));
app.MapGet("/", () => Results.Redirect("/health"));

app.Run();

public partial class Program;
