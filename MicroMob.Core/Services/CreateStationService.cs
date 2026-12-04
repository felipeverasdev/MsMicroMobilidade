using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class CreateStationService
{
    private readonly IStationRepository _stationRepository;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<CreateStationService> _logger;

    public CreateStationService(
        IStationRepository stationRepository,
        IUserRepository userRepository,
        ILogger<CreateStationService> logger)
    {
        _stationRepository = stationRepository;
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<StationResponse> ExecuteAsync(CreateStationRequest request)
    {
        try
        {
            var normalizedName = request.Name?.Trim() ?? string.Empty;
            _logger.LogDebug("Attempting to create station with name {StationName} for user ID {UserId}", normalizedName, request.UserId);

            if (request.UserId <= 0)
                throw new StationException("A estação deve estar vinculada a um usuário válido.", nameof(request.UserId));

            if (!string.IsNullOrWhiteSpace(normalizedName) && await _stationRepository.ExistsByNameAsync(normalizedName))
                throw new ConflictException($"Já existe uma estação com o nome '{normalizedName}'.", nameof(request.Name));

            var user = await _userRepository.GetByIdWithStationsAsync(request.UserId);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{request.UserId}'.", nameof(request.UserId));

            var station = request.ToDomain();
            var previousRole = user.Role;

            user.AddStation(station);

            await _stationRepository.AddAsync(station);

            if (user.Role != previousRole)
            {
                await _userRepository.UpdateAsync(user);
                _logger.LogInformation("User {UserId} promoted from {PreviousRole} to {NewRole}", request.UserId, previousRole, user.Role);
            }

            _logger.LogInformation("Station created successfully for user ID {UserId}", request.UserId);
            return station.ToResponse();
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with ID {UserId} not found while creating station", request.UserId);
            throw;
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while creating station: {Message}", ex.Message);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("User rule violation while creating station for user {UserId} on field {Field}", request.UserId, ex.ParamName);
            throw;
        }
        catch (StationException ex)
        {
            _logger.LogWarning("Business rule violation while creating station: {Message}", ex.Message);
            throw;
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid address while creating station on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while creating the station");
            throw;
        }
    }
}
