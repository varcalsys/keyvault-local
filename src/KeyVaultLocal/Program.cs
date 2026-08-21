using KeyVaultLocal.Application;
using KeyVaultLocal.Components;
using KeyVaultLocal.Infrastructure.Azure;
using KeyVaultLocal.Infrastructure.Security;
using KeyVaultLocal.Infrastructure.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<IAppDataPathProvider, WindowsAppDataPathProvider>();
builder.Services.AddSingleton<ICredentialProtector, DpapiCredentialProtector>();
builder.Services.AddSingleton<IVaultRegistry, JsonVaultRegistry>();
builder.Services.AddSingleton<ISecretVaultClient, AzureSecretVaultClient>();
builder.Services.AddSingleton<KeyVaultWorkspace>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store, no-cache, max-age=0";
    context.Response.Headers.Pragma = "no-cache";
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});

app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
