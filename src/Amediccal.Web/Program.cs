using Amediccal.Web.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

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
}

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

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

if (!string.IsNullOrWhiteSpace(connectionString))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AmediccalDbContext>();

    try
    {
        if (db.Database.CanConnect())
        {
            app.Logger.LogInformation("Conexion a AmediccalDB establecida.");
        }
        else
        {
            app.Logger.LogWarning("No fue posible establecer conexion con AmediccalDB.");
        }
    }
    catch (Exception exception)
    {
        app.Logger.LogWarning(
            exception,
            "No fue posible conectar con SQL Server. Verifique Docker, la cadena de conexion y MSSQL_SA_PASSWORD.");
    }
}
else
{
    app.Logger.LogWarning(
        "AmediccalDB no esta configurada. Defina ConnectionStrings:Amediccal o MSSQL_SA_PASSWORD.");
}

app.Run();
