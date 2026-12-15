using System.Text;
using System.Text.Json.Serialization;
using MicroMob.API.Middlewares;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Services;
using MicroMob.Infra.Data;
using MicroMob.Infra.Repositories;
using MicroMob.Infra.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();

builder.Logging.AddSimpleConsole(options =>
{
    options.TimestampFormat = "[yyyy-MM-dd HH:mm:ss] ";
    options.SingleLine = true;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("A configuração 'Jwt' é obrigatória.");

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey) || Encoding.UTF8.GetByteCount(jwtSettings.SecretKey) < 32)
    throw new InvalidOperationException("A chave secreta 'Jwt:SecretKey' deve conter ao menos 32 bytes.");

builder.Services.AddSingleton(jwtSettings);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IStationRepository, StationRepository>();
builder.Services.AddScoped<ISpaceRepository, SpaceRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IVehicleRepository, VehicleRepository>();

builder.Services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();

builder.Services.AddScoped<CreateStationService>();
builder.Services.AddScoped<GetAllStationsService>();
builder.Services.AddScoped<GetStationService>();
builder.Services.AddScoped<UpdateStationService>();
builder.Services.AddScoped<ChangeStationStatusService>();
builder.Services.AddScoped<DeleteStationService>();

builder.Services.AddScoped<CreateSpaceService>();
builder.Services.AddScoped<GetAllSpacesService>();
builder.Services.AddScoped<GetSpaceService>();
builder.Services.AddScoped<UpdateSpaceService>();
builder.Services.AddScoped<OccupySpaceService>();
builder.Services.AddScoped<ReleaseSpaceService>();
builder.Services.AddScoped<DeleteSpaceService>();

builder.Services.AddScoped<CreateUserService>();
builder.Services.AddScoped<GetAllUsersService>();
builder.Services.AddScoped<GetUserService>();
builder.Services.AddScoped<UpdateUserService>();
builder.Services.AddScoped<ChangeUserStatusService>();
builder.Services.AddScoped<DeleteUserService>();
builder.Services.AddScoped<AuthService>();

builder.Services.AddScoped<CreateVehicleService>();
builder.Services.AddScoped<GetAllVehiclesService>();
builder.Services.AddScoped<GetVehicleService>();
builder.Services.AddScoped<UpdateVehicleService>();
builder.Services.AddScoped<ChangeVehicleStatusService>();
builder.Services.AddScoped<DeleteVehicleService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    var seedLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("AdminUserSeeder");
    var adminSeedSettings = builder.Configuration.GetSection("AdminSeed").Get<AdminSeedSettings>() ?? new AdminSeedSettings();

    await AdminUserSeeder.SeedAsync(dbContext, passwordHasher, adminSeedSettings, seedLogger);
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Microsserviço gerenciador de estações e vagas de micromobilidade - API v1");
    });
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
