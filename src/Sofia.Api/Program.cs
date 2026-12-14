using IdentityAndStaff;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddIdentityAndStaff(builder.Configuration, builder.Environment);

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "Hello World!");
app.MapIdentityAndStaffEndpoints();

app.Run();

// Exposes the entry point to WebApplicationFactory in integration tests.
public partial class Program;
