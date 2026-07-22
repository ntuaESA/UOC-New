using Microsoft.AspNetCore.Authentication.Negotiate;
using NTUA.UOC.Application.Models;
using NTUA.UOC.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

var allowAnonymousDevelopmentAccess =
    builder.Environment.IsDevelopment() &&
    builder.Configuration.GetValue<bool>("Authentication:AllowAnonymousInDevelopment");

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Services.AddRazorPages(options =>
{
    if (allowAnonymousDevelopmentAccess)
    {
        options.Conventions.AllowAnonymousToFolder("/");
    }
    else
    {
        options.Conventions.AuthorizeFolder("/");
    }
});
builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme).AddNegotiate();
builder.Services.AddAuthorization(options => options.FallbackPolicy = options.DefaultPolicy);
builder.Services.Configure<UocAppInfo>(builder.Configuration.GetSection("AppInfo"));
builder.Services.AddUocInfrastructure(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", application = "NTUA UOC" })).AllowAnonymous();
app.MapRazorPages();
app.Run();

public partial class Program;
