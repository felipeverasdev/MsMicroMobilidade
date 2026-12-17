using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class UpdateStationService
{
    private readonly IStationRepository _repository;
    private readonly ILogger<UpdateStationService> _logger;

    public UpdateStationService(IStationRepository repository, ILogger<UpdateStationService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<StationResponse> ExecuteAsync(
        long id,
        UpdateStationRequest request,
        long requesterId = 0,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem editar estações.");

            _logger.LogDebug("Attempting to update station with ID {StationId}", id);
            var station = await _repository.GetByIdWithSpacesAsync(id);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && station.UserId != requesterId)
                throw new ForbiddenException("Você só pode editar as suas próprias estações.");

            var normalizedName = request.Name?.Trim() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(normalizedName) && await _repository.ExistsByNameExcludingIdAsync(normalizedName, id))
                throw new ConflictException($"Já existe outra estação cadastrada com o nome '{normalizedName}'.", nameof(request.Name));

            if (request.Address is null)
                throw new StationException("O endereço da estação é obrigatório.", nameof(request.Address));

            station.UpdateDetails(
                request.Name ?? string.Empty,
                request.Address.ToDomain(),
                request.TotalCapacity,
                request.Is24Hours,
                request.OpeningTime,
                request.ClosingTime,
                request.ReferencePoint);

            await _repository.UpdateAsync(station);

            _logger.LogInformation("Station updated successfully");
            return station.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to update station {StationId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Station with ID {StationId} not found", id);
            throw;
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while updating station: {Message}", ex.Message);
            throw;
        }
        catch (StationException ex)
        {
            _logger.LogWarning("Business rule violation while updating station: {Message}", ex.Message);
            throw;
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid address while updating station: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while updating the station");
            throw;
        }
    }
}
