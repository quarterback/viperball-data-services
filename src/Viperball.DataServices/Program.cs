using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;
using Viperball.DataServices.Api;
using Viperball.DataServices.Components;
using Viperball.DataServices.Data;
using Viperball.DataServices.Services;

var builder = WebApplication.CreateBuilder(args);
var entraEnabled = builder.Configuration.GetValue<bool>("AzureAd:Enabled");

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks().AddDbContextCheck<ViperballDbContext>();
builder.Services.AddAuthorization();
if (entraEnabled)
{
    builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
        .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"));
    builder.Services.AddControllersWithViews().AddMicrosoftIdentityUI();
}

builder.Services.AddDbContext<ViperballDbContext>(options =>
{
    if (string.Equals(builder.Configuration["Persistence:Provider"], "InMemory", StringComparison.OrdinalIgnoreCase))
    {
        options.UseInMemoryDatabase("ViperballDataServicesDemo");
    }
    else
    {
        options.UseSqlServer(builder.Configuration.GetConnectionString("ViperballRecords"));
    }
});
builder.Services.AddScoped<ReconciliationService>();
builder.Services.AddScoped<GameIngestionService>();
builder.Services.AddScoped<GameAdminService>();
builder.Services.AddScoped<ResearchService>();
builder.Services.AddScoped<OperatorContext>();

var app = builder.Build();
await DbInitializer.InitializeAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
else
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();
app.UseAntiforgery();
if (entraEnabled)
{
    app.UseAuthentication();
    app.MapControllers();
}
app.UseAuthorization();

var razorEndpoints = app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
if (entraEnabled)
{
    razorEndpoints.RequireAuthorization();
}
app.MapApiEndpoints(entraEnabled);
app.MapHealthChecks("/health");
app.Run();

public partial class Program;
