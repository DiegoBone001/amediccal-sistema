using Amediccal.Web.Data;
using Amediccal.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Amediccal.Web.Models;
using Amediccal.Web.Filters;
using Microsoft.AspNetCore.Authorization;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(opciones =>
{
    opciones.Filters.Add<ExigirCambioClaveFilter>();
});

var connectionPassword = builder.Configuration["MSSQL_SA_PASSWORD"];
var connectionString = builder.Configuration.GetConnectionString("Amediccal");

if (string.IsNullOrWhiteSpace(connectionString) && !string.IsNullOrWhiteSpace(connectionPassword))
{
    connectionString =
        $"Server=localhost,1433;Database=AmediccalDB;User Id=sa;Password={connectionPassword};TrustServerCertificate=True;";
}

if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<AmediccalDbContext>(
        options => options.UseSqlServer(connectionString));

    // Estos servicios necesitan la base; sin ella el login muestra un aviso.
    builder.Services.AddScoped<IServicioAutenticacion, ServicioAutenticacion>();
    builder.Services.AddScoped<IServicioCambioClave, ServicioCambioClave>();
    builder.Services.AddScoped<IServicioSesion, ServicioSesion>();
    builder.Services.AddScoped<IServicioUsuarios, ServicioUsuarios>();
    builder.Services.AddScoped<IServicioEstadoUsuarios, ServicioEstadoUsuarios>();
}

builder.Services.AddScoped<IDatabaseHealthService, DatabaseHealthService>();
builder.Services.AddSingleton<IServicioClaves, ServicioClaves>();
builder.Services.AddScoped<IServicioRestablecerClave, ServicioRestablecerClave>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IServicioBitacora, ServicioBitacora>();
builder.Services.AddScoped<IServicioPacientes, ServicioPacientes>();
builder.Services.AddScoped<IServicioAtenciones, ServicioAtenciones>();
builder.Services.AddScoped<IServicioSignosVitales, ServicioSignosVitales>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.LoginPath = "/Cuenta/Login";
        opciones.AccessDeniedPath = "/Home/AccesoDenegado";
        opciones.Cookie.Name = "Amediccal.Sesion";
        opciones.Cookie.HttpOnly = true;
        opciones.Cookie.SameSite = SameSiteMode.Lax;
        opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
        opciones.SlidingExpiration = true;
        // En cada petición se comprueba que el usuario siga activo y que su
        // clave y rol no hayan cambiado desde que inició sesión. Sin base de
        // datos no se puede comprobar, así que la sesión se rechaza.
        opciones.Events.OnValidatePrincipal = async contexto =>
        {
            var sesion = contexto.HttpContext.RequestServices.GetService<IServicioSesion>();
            if (sesion is null || !await sesion.EsValidaAsync(contexto.Principal))
            {
                contexto.RejectPrincipal();
                await contexto.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization(opciones =>
{
    opciones.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});   

builder.Services.Configure<OpcionesSeguridad>(builder.Configuration.GetSection("Seguridad"));
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var healthService = scope.ServiceProvider.GetRequiredService<IDatabaseHealthService>();
    var healthStatus = await healthService.CheckAsync();

    if (healthStatus.IsConnected)
    {
        app.Logger.LogInformation("{Message}", healthStatus.Message);
    }
    else
    {
        app.Logger.LogWarning("{Message}", healthStatus.Message);
    }
}
if (app.Environment.IsDevelopment())
{
    using var ambitoDesarrollo = app.Services.CreateScope();
    await AdministradorDesarrollo.CrearSiHaceFaltaAsync(
        ambitoDesarrollo.ServiceProvider, app.Configuration, app.Logger);
}
app.Run();
