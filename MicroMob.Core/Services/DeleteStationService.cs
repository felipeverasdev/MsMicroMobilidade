using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models.Exceptions;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class DeleteStationService
{
    private readonly IStationRepository _repository;
    private readonly ILogger<DeleteStationService> _logger;

    public DeleteStationService(IStationRepository repository, ILogger<DeleteStationService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task ExecuteAsync(
        long id,
        long requesterId = 0,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem excluir estações.");

            _logger.LogDebug("Attempting to delete station with ID {StationId}", id);
            var station = await _repository.GetByIdWithSpacesAsync(id);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && station.UserId != requesterId)
                throw new ForbiddenException("Você só pode excluir as suas próprias estações.");

            station.Deactivate();

            await _repository.UpdateAsync(station);

            _logger.LogInformation("Station deleted successfully");
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to delete station {StationId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Station with ID {StationId} not found", id);
            throw;
        }
        catch (StationException ex)
        {
            _logger.LogWarning("Business rule violation while deleting station: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while deleting the station");
            throw;
        }
    }
}
