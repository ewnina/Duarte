using Microsoft.EntityFrameworkCore;
using PrestamoEspecial.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=prestamo.db"));

builder.Services.AddScoped<PrestamoEspecial.Services.CuentaPrestamoService>();
builder.Services.Configure<PrestamoEspecial.Services.ReciboOptions>(builder.Configuration.GetSection("Recibo"));
builder.Services.AddScoped<PrestamoEspecial.Services.ReciboService>();
builder.Services.AddScoped<PrestamoEspecial.Services.DashboardService>();
builder.Services.AddScoped<PrestamoEspecial.Services.ConfiguracionService>();
builder.Services.AddScoped<PrestamoEspecial.Services.PagareService>();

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
