using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PrestamoEspecial.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWindowsService(o => o.ServiceName = "PrestamoEspecial");

// Add services to the container.
builder.Services.AddControllersWithViews();

var cadenaConexion = new SqliteConnectionStringBuilder(
    builder.Configuration.GetConnectionString("Default") ?? "Data Source=prestamo.db");
if (!Path.IsPathRooted(cadenaConexion.DataSource))
    cadenaConexion.DataSource = Path.Combine(builder.Environment.ContentRootPath, cadenaConexion.DataSource);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(cadenaConexion.ToString()));

builder.Services.AddScoped<PrestamoEspecial.Services.CuentaPrestamoService>();
builder.Services.Configure<PrestamoEspecial.Services.ReciboOptions>(builder.Configuration.GetSection("Recibo"));
builder.Services.AddScoped<PrestamoEspecial.Services.ReciboService>();
builder.Services.AddScoped<PrestamoEspecial.Services.DashboardService>();
builder.Services.AddScoped<PrestamoEspecial.Services.ConfiguracionService>();
builder.Services.AddScoped<PrestamoEspecial.Services.PagareService>();
builder.Services.AddScoped<PrestamoEspecial.Services.DatosPruebaService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

var cultura = new System.Globalization.CultureInfo("en-US");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(cultura),
    SupportedCultures = [cultura],
    SupportedUICultures = [cultura]
});

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
