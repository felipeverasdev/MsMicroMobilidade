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

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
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

builder.Services.AddScoped<IStationRepository, StationRepository>();
builder.Services.AddScoped<ISpaceRepository, SpaceRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IVehicleRepository, VehicleRepository>();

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
builder.Services.AddScoped<UserAuthorizationService>();

builder.Services.AddScoped<CreateVehicleService>();
builder.Services.AddScoped<GetAllVehiclesService>();
builder.Services.AddScoped<GetVehicleService>();
builder.Services.AddScoped<UpdateVehicleService>();
builder.Services.AddScoped<ChangeVehicleStatusService>();
builder.Services.AddScoped<DeleteVehicleService>();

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

app.UseCors("AllowFrontend");

app.MapControllers();

app.Run();
