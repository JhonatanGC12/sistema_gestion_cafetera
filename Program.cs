using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Application.Services;
using sistema_gestion_cafetera.Core.Interfaces;
using sistema_gestion_cafetera.Infrastructure.Data;
using sistema_gestion_cafetera.Infrastructure.External;
using sistema_gestion_cafetera.Infrastructure.Seed;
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

// SDGCC-58/80: carga opcional del catálogo de insumos y reglas (datos de demostración o del piloto).
// Se activa con Seed:CargarCatalogo=true (variable de entorno Seed__CargarCatalogo=true).
if (app.Configuration.GetValue<bool>("Seed:CargarCatalogo"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate(); // crea/actualiza el esquema si hace falta (idempotente)

    var ruta = Path.Combine(
        app.Environment.ContentRootPath,
        app.Configuration["Seed:RutaCatalogo"] ?? "Infrastructure/Seed/CatalogoFertilizacion.json");

    var registro = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");
    var carga = await CatalogoSeeder.CargarAsync(db, await File.ReadAllTextAsync(ruta));

    if (carga.Exito)
        registro.LogInformation(
            "Catalogo cargado: {InsumosCreados} insumo(s) nuevo(s), {InsumosActualizados} actualizado(s), {ReglasCreadas} regla(s) nueva(s), {ReglasOmitidas} ya existian.",
            carga.InsumosCreados, carga.InsumosActualizados, carga.ReglasCreadas, carga.ReglasOmitidas);
    else
        registro.LogError("Catalogo NO cargado: {Errores}", string.Join(" | ", carga.Errores));
}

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
