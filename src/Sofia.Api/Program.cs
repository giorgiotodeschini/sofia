using IdentityAndStaff;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddIdentityAndStaff(builder.Configuration, builder.Environment);

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "Hello World!");
app.MapIdentityAndStaffEndpoints();

await app.RunAsync();
