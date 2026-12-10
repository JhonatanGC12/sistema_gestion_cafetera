using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Application.Services;
using sistema_gestion_cafetera.Core.Interfaces;
using sistema_gestion_cafetera.Infrastructure.Data;
using sistema_gestion_cafetera.Infrastructure.External;
using DotNetEnv;

Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
//DB
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IFincaRepository, FincaRepository>();
builder.Services.AddScoped<ICultivoRepository, CultivoRepository>();
builder.Services.AddScoped<ICalendarioHistorialRepository, CalendarioHistorialRepository>();
builder.Services.AddScoped<INotificacionRepository, NotificacionRepository>();
builder.Services.AddScoped<IReglaFertilizacionRepository, ReglaFertilizacionRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();

// Servicios (lógica de negocio)
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IFincaService, FincaService>();
builder.Services.AddScoped<ICultivoService, CultivoService>();


builder.Services.AddScoped<ICalendarioService, CalendarioService>();

// RF-02 + RF-03: calcula el calendario del cultivo con las reglas y programa sus notificaciones.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICalendarioGenerador, CalendarioGeneradorService>();

// Servicios (lógica de negocio)
builder.Services.AddScoped<IHistorialService, HistorialService>();

builder.Services.AddHttpClient<IWhatsAppService, WhatsAppService>();

// RF-03: sin este registro POST /api/v1/notificaciones/despachar falla al resolver el controller (500).
builder.Services.AddScoped<INotificacionService, NotificacionService>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Necesario para que el proyecto de pruebas pueda usar WebApplicationFactory<Program>.
public partial class Program { }
