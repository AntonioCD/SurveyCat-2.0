using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using SurveyCat.Backend.Data;
using SurveyCat.Backend.Helpers;
using SurveyCat.Backend.Repositories.Implementations;
using SurveyCat.Backend.Repositories.Interfaces;
using SurveyCat.Backend.UnitsOfWork.Implementations;
using SurveyCat.Backend.UnitsOfWork.Interfaces;
using SurveyCat.Shared.Entities;
using System.IO;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(x => x.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);
builder.Services.AddOpenApi();
builder.Services.AddDbContext<DataContext>(x => x.UseSqlServer("name=LocalConnection"));
builder.Services.AddTransient<SeedDb>();

builder.Services.AddScoped(typeof(IGenericUnitOfWork<>), typeof(GenericUnitOfWork<>));
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

builder.Services.AddScoped<IAdjuntosRepository, AdjuntosRepository>();
builder.Services.AddScoped<IBarriosComarcasRepository, BarriosComarcasRepository>();
builder.Services.AddScoped<ICaseriosRepository, CaseriosRepository>();
builder.Services.AddScoped<IColindantesRepository, ColindantesRepository>();
builder.Services.AddScoped<IConflictosRepository, ConflictosRepository>();
builder.Services.AddScoped<IControlesCalidadRepository, ControlesCalidadRepository>();
builder.Services.AddScoped<IDepartamentosRepository, DepartamentosRepository>();
builder.Services.AddScoped<IDiccionariosRepository, DiccionariosRepository>();
builder.Services.AddScoped<IDocumentosAnexosRepository, DocumentosAnexosRepository>();
builder.Services.AddScoped<IEncuestasAutorizadasRepository, EncuestasAutorizadasRepository>();
builder.Services.AddScoped<IOcupantesRepository, OcupantesRepository>();
builder.Services.AddScoped<IFichasRepository, FichasRepository>();
builder.Services.AddScoped<IJornadasRepository, JornadasRepository>();
builder.Services.AddScoped<IMunicipiosRepository, MunicipiosRepository>();
builder.Services.AddScoped<IPersonalEncuestasRepository, PersonalEncuestasRepository>();
builder.Services.AddScoped<IPersonasRepository, PersonasRepository>();
builder.Services.AddScoped<IPropietariosRepository, PropietariosRepository>();
builder.Services.AddScoped<ISectoresRepository, SectoresRepository>();
builder.Services.AddScoped<IUsersRepository, UsersRepository>();

builder.Services.AddScoped<IAdjuntosUnitOfWork, AdjuntosUnitOfWork>();
builder.Services.AddScoped<IBarriosComarcasUnitOfWork, BarriosComarcasUnitOfWork>();
builder.Services.AddScoped<ICaseriosUnitOfWork, CaseriosUnitOfWork>();
builder.Services.AddScoped<IColindantesUnitOfWork, ColindantesUnitOfWork>();
builder.Services.AddScoped<IConflictosUnitOfWork, ConflictosUnitOfWork>();
builder.Services.AddScoped<IControlesCalidadUnitOfWork, ControlesCalidadUnitOfWork>();
builder.Services.AddScoped<IDepartamentosUnitOfWork, DepartamentosUnitOfWork>();
builder.Services.AddScoped<IDiccionariosUnitOfWork, DiccionariosUnitOfWork>();
builder.Services.AddScoped<IDocumentosAnexosUnitOfWork, DocumentosAnexosUnitOfWork>();
builder.Services.AddScoped<IEncuestasAutorizadasUnitOfWork, EncuestasAutorizadasUnitOfWork>();
builder.Services.AddScoped<IOcupantesUnitOfWork, OcupantesUnitOfWork>();
builder.Services.AddScoped<IFichasUnitOfWork, FichasUnitOfWork>();
builder.Services.AddScoped<IJornadasUnitOfWork, JornadasUnitOfWork>();
builder.Services.AddScoped<IMunicipiosUnitOfWork, MunicipiosUnitOfWork>();
builder.Services.AddScoped<IPersonalEncuestasUnitOfWork, PersonalEncuestasUnitOfWork>();
builder.Services.AddScoped<IPropietariosUnitOfWork, PropietariosUnitOfWork>();
builder.Services.AddScoped<IPersonasUnitOfWork, PersonasUnitOfWork>();
builder.Services.AddScoped<ISectoresUnitOfWork, SectoresUnitOfWork>();
builder.Services.AddScoped<IUsersUnitOfWork, UsersUnitOfWork>();

builder.Services.AddScoped<IPersonasHelper, PersonasHelper>();
builder.Services.AddScoped<IFichasSyncHelper, FichasSyncHelper>();
builder.Services.AddScoped<IControlesCalidadHelper, ControlesCalidadHelper>();

builder.Services.AddIdentity<User, IdentityRole>(x =>
{
    x.User.RequireUniqueEmail = false;
    x.Password.RequireDigit = false;
    x.Password.RequiredUniqueChars = 0;
    x.Password.RequireLowercase = false;
    x.Password.RequireNonAlphanumeric = false;
    x.Password.RequireUppercase = false;
})
    .AddEntityFrameworkStores<DataContext>()
    .AddDefaultTokenProviders();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(x => x.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["jwtKey"]!)),
        ClockSkew = TimeSpan.Zero
    });

builder.Logging.SetMinimumLevel(LogLevel.Debug);
builder.Logging.AddConsole();

var app = builder.Build();
SeedData(app);

void SeedData(WebApplication app)
{
    var scopedFactory = app.Services.GetService<IServiceScopeFactory>();

    using (var scope = scopedFactory!.CreateScope())
    {
        var service = scope.ServiceProvider.GetService<SeedDb>();
        service!.SeedAsync().Wait();
    }
}

if (app.Environment.IsDevelopment())
{
    // Esto expone el JSON en /openapi/v1.json
    app.MapOpenApi();

    // Esto agrega la interfaz gráfica de Swagger UI
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SurveyCat API v1");
        options.RoutePrefix = "";
    });
}

app.UseHttpsRedirection();

// =========================================================================
// CONFIGURACIÓN DEL PROVEEDOR DE ARCHIVOS FÍSICOS DESDE APPSETTINGS
// =========================================================================
var localFolderPath = builder.Configuration["StorageSettings:LocalFolderPath"]
                      ?? @"C:\SurveyCatFiles\Adjuntos"; // Valor por defecto si no existe

if (!Directory.Exists(localFolderPath))
{
    Directory.CreateDirectory(localFolderPath);
}

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(localFolderPath),
    RequestPath = "/localfiles"
});
// =========================================================================

app.UseAuthorization();
app.MapControllers();
app.Run();