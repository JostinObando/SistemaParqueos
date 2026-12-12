using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SistemaParqueos.Models.Personalizados;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSignalR();

var autenticacion = builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.LoginPath = "/Cuenta/IniciarSesion";
        opciones.AccessDeniedPath = "/Cuenta/AccesoDenegado";
        opciones.Cookie.HttpOnly = true;
        opciones.Cookie.SameSite = SameSiteMode.Lax;
        opciones.EventsType = typeof(SistemaParqueos.Seguridad.EventosCookie);
    })
    .AddCookie("Externa");

if (!string.IsNullOrWhiteSpace(builder.Configuration["Authentication:Google:ClientId"]))
{
    autenticacion.AddGoogle(opciones =>
    {
        opciones.SignInScheme = "Externa";
        opciones.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
        opciones.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
        opciones.ClaimActions.MapCustomJson("email_verified", json =>
            json.TryGetProperty("email_verified", out var valor) ||
            json.TryGetProperty("verified_email", out valor)
                ? valor.GetRawText()
                : null);
    });
}

builder.Services.AddScoped<SistemaParqueos.Seguridad.EventosCookie>();

builder.Services.AddAuthorization(opciones =>
{
    opciones.AddPolicy(PoliticasSistema.Cajero, politica =>
        politica.RequireRole(RolesSistema.Cajero, RolesSistema.Administrador));

    opciones.AddPolicy(PoliticasSistema.Administrador, politica =>
        politica.RequireRole(RolesSistema.Administrador));
});

// Registrar repositorios PRQ
builder.Services.AddDbContext<SistemaParqueos.Data.ParqueosContext>(
    opciones => opciones.UseNpgsql(
        builder.Configuration.GetConnectionString("PostgreSQL")));

var origenDatos = builder.Configuration["OrigenDatos"] ?? "Json";

if (origenDatos.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<
        SistemaParqueos.Repositories.Interfaces.IAutomovilRepository,
        SistemaParqueos.Repositories.BaseDatos.AutomovilRepositoryBD>();

    builder.Services.AddScoped<
        SistemaParqueos.Repositories.Interfaces.IParqueoRepository,
        SistemaParqueos.Repositories.BaseDatos.ParqueoRepositoryBD>();

    builder.Services.AddScoped<
        SistemaParqueos.Repositories.Interfaces.IIngresoRepository,
        SistemaParqueos.Repositories.BaseDatos.IngresoRepositoryBD>();

    builder.Services.AddScoped<
        SistemaParqueos.Repositories.Interfaces.IUsuarioRepository,
        SistemaParqueos.Repositories.BaseDatos.UsuarioRepositoryBD>();
}
else
{
    builder.Services.AddScoped<
        SistemaParqueos.Repositories.Interfaces.IAutomovilRepository,
        SistemaParqueos.Repositories.Json.AutomovilRepositoryJson>();

    builder.Services.AddScoped<
        SistemaParqueos.Repositories.Interfaces.IParqueoRepository,
        SistemaParqueos.Repositories.Json.ParqueoRepositoryJson>();

    builder.Services.AddScoped<
        SistemaParqueos.Repositories.Interfaces.IIngresoRepository,
        SistemaParqueos.Repositories.Json.IngresoRepositoryJson>();

    builder.Services.AddScoped<
        SistemaParqueos.Repositories.Interfaces.IUsuarioRepository,
        SistemaParqueos.Repositories.Json.UsuarioRepositoryJson>();
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

if (app.Environment.IsDevelopment() ||
    app.Configuration.GetValue<bool>("HabilitarSwagger"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapHub<SistemaParqueos.Hubs.EstadisticasHub>("/hubs/estadisticas");


app.Run();



