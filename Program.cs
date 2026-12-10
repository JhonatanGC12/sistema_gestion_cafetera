using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Application.Services;
using sistema_gestion_cafetera.Core.Interfaces;
using sistema_gestion_cafetera.Infrastructure.Data;
using sistema_gestion_cafetera.Infrastructure.External;
using sistema_gestion_cafetera.Infrastructure.Seed;
using sistema_gestion_cafetera.Core.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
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

// SDGCC-71 · CORS: la interfaz web (otro origen, p. ej. http://localhost:5173) solo puede llamar a la API
// si su origen está en Cors:Origenes (appsettings.json o variable Cors__Origenes__0=...).
var origenesPermitidos = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(opciones =>
    opciones.AddPolicy("Interfaz", politica =>
    {
        if (origenesPermitidos.Length > 0)
            politica.WithOrigins(origenesPermitidos).AllowAnyHeader().AllowAnyMethod();
    }));

// SDGCC-72 · Los 400 de validación (DataAnnotations o JSON roto) salen con { mensaje, errores } y no con
// el ProblemDetails por defecto de ASP.NET, para que la interfaz maneje UN solo formato de error.
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(opciones =>
    {
        opciones.InvalidModelStateResponseFactory = contexto =>
            new BadRequestObjectResult(new
            {
                mensaje = RespuestasDeError.MensajeValidacion,
                errores = RespuestasDeError.ErroresPorCampo(contexto.ModelState)
            });
    });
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

    // SDGCC-71 · Documentación interactiva (Swagger UI) en http://localhost:5172/docs
    // Lee la especificación que genera la propia API en /openapi/v1.json. Solo en Development.
    app.MapGet("/docs", () => Results.Content(PaginaDeDocumentacion.Html, "text/html; charset=utf-8"))
       .ExcludeFromDescription();
}

// SDGCC-72 · Cualquier excepción no controlada sale como 500 { mensaje } (sin detalles internos);
// el detalle completo queda solo en el log del servidor.
app.UseExceptionHandler(rama => rama.Run(async contexto =>
{
    var error = contexto.Features.Get<IExceptionHandlerFeature>()?.Error;
    if (error != null)
        app.Logger.LogError(error, "Error no controlado en {Metodo} {Ruta}", contexto.Request.Method, contexto.Request.Path);

    contexto.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await contexto.Response.WriteAsJsonAsync(new { mensaje = RespuestasDeError.MensajeErrorInterno });
}));

app.UseHttpsRedirection();

// SDGCC-74: la interfaz web (wwwroot) la sirve la propia API en "/", sin servidor ni compilación aparte.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors("Interfaz");

app.UseAuthorization();

app.MapControllers();

app.Run();

// Necesario para que el proyecto de pruebas pueda usar WebApplicationFactory<Program>.
public partial class Program { }

/// <summary>Página HTML mínima que carga Swagger UI desde un CDN y apunta a /openapi/v1.json.</summary>
internal static class PaginaDeDocumentacion
{
    public const string Html = """
        <!DOCTYPE html>
        <html lang="es">
        <head>
          <meta charset="utf-8" />
          <title>API Guía Cafetera - Documentación</title>
          <meta name="viewport" content="width=device-width, initial-scale=1" />
          <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5.17.14/swagger-ui.css" />
        </head>
        <body>
          <div id="swagger-ui"></div>
          <script src="https://unpkg.com/swagger-ui-dist@5.17.14/swagger-ui-bundle.js"></script>
          <script>
            window.ui = SwaggerUIBundle({ url: '/openapi/v1.json', dom_id: '#swagger-ui', deepLinking: true });
          </script>
        </body>
        </html>
        """;
}
