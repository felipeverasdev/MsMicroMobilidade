using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class CreateStationService
{
    private readonly IStationRepository _repository;
    private readonly ILogger<CreateStationService> _logger;

    public CreateStationService(IStationRepository repository, ILogger<CreateStationService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<StationResponse> ExecuteAsync(CreateStationRequest request)
    {
        try
        {
            var normalizedName = request.Name?.Trim() ?? string.Empty;
            _logger.LogDebug("Attempting to create station with name {StationName}", normalizedName);

            if (!string.IsNullOrWhiteSpace(normalizedName) && await _repository.ExistsByNameAsync(normalizedName))
                throw new ConflictException($"Já existe uma estação com o nome '{normalizedName}'.", nameof(request.Name));

            var station = request.ToDomain();

            await _repository.AddAsync(station);

            _logger.LogInformation("Station created successfully");
            return station.ToResponse();
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while creating station: {Message}", ex.Message);
            throw;
        }
        catch (StationException ex)
        {
            _logger.LogWarning("Business rule violation while creating station: {Message}", ex.Message);
            throw;
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid address while creating station: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while creating the station");
            throw;
        }
    }
}
