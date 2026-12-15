using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class CreateSpaceService
{
    private readonly ISpaceRepository _spaceRepository;
    private readonly IStationRepository _stationRepository;
    private readonly ILogger<CreateSpaceService> _logger;

    public CreateSpaceService(ISpaceRepository spaceRepository, IStationRepository stationRepository, ILogger<CreateSpaceService> logger)
    {
        _spaceRepository = spaceRepository;
        _stationRepository = stationRepository;
        _logger = logger;
    }

    public async Task<SpaceResponse> ExecuteAsync(CreateSpaceRequest request)
    {
        try
        {
            var normalizedCode = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;
            _logger.LogDebug("Attempting to create parking space with code {SpaceCode} for station ID {StationId}", normalizedCode, request.StationId);

            if (!string.IsNullOrWhiteSpace(normalizedCode) && await _spaceRepository.ExistsByCodeAsync(normalizedCode))
                throw new ConflictException($"Já existe uma vaga cadastrada com o código '{normalizedCode}'.", nameof(request.Code));

            var station = await _stationRepository.GetByIdWithSpacesAsync(request.StationId);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{request.StationId}'.", nameof(request.StationId));

            var space = new Space(request.StationId, normalizedCode, request.SpaceType, request.AllowedVehicleType, request.HasChargingPoint);

            station.AddSpace(space);

            await _spaceRepository.AddAsync(space);

            _logger.LogInformation("Parking space created successfully");
            return space.ToResponse();
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while creating parking space: {Message}", ex.Message);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Station with ID {StationId} not found while creating parking space", request.StationId);
            throw;
        }
        catch (SpaceException ex)
        {
            _logger.LogWarning("Business rule violation while creating parking space: {Message}", ex.Message);
            throw;
        }
        catch (StationException ex)
        {
            _logger.LogWarning("Station rule violation while adding parking space: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while creating the parking space");
            throw;
        }
    }
}
