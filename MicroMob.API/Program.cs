using System.Text.Json.Serialization;
using MicroMob.API.Middlewares;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Services;
using MicroMob.Infra.Data;
using MicroMob.Infra.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();

builder.Logging.AddSimpleConsole(options =>
{
    options.TimestampFormat = "[yyyy-MM-dd HH:mm:ss] ";
    options.SingleLine = true;
});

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

// Repositories
builder.Services.AddScoped<IStationRepository, StationRepository>();
builder.Services.AddScoped<ISpaceRepository, SpaceRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// Station Services
builder.Services.AddScoped<CreateStationService>();
builder.Services.AddScoped<GetAllStationsService>();
builder.Services.AddScoped<GetStationService>();
builder.Services.AddScoped<UpdateStationService>();
builder.Services.AddScoped<ChangeStationStatusService>();
builder.Services.AddScoped<DeleteStationService>();

// Space Services
builder.Services.AddScoped<CreateSpaceService>();
builder.Services.AddScoped<GetAllSpacesService>();
builder.Services.AddScoped<GetSpaceService>();
builder.Services.AddScoped<UpdateSpaceService>();
builder.Services.AddScoped<OccupySpaceService>();
builder.Services.AddScoped<ReleaseSpaceService>();
builder.Services.AddScoped<DeleteSpaceService>();

// User Services
builder.Services.AddScoped<CreateUserService>();
builder.Services.AddScoped<GetAllUsersService>();
builder.Services.AddScoped<GetUserService>();
builder.Services.AddScoped<UpdateUserService>();
builder.Services.AddScoped<ChangeUserStatusService>();
builder.Services.AddScoped<DeleteUserService>();
builder.Services.AddScoped<UserAuthorizationService>();

var app = builder.Build();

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

app.MapControllers();

app.Run();
