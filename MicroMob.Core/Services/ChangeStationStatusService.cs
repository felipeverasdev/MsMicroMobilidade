using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class ChangeStationStatusService
{
    private readonly IStationRepository _repository;
    private readonly ILogger<ChangeStationStatusService> _logger;

    public ChangeStationStatusService(IStationRepository repository, ILogger<ChangeStationStatusService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<StationResponse> ExecuteAsync(
        long id,
        UpdateStationStatusRequest request,
        long requesterId = 0,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem alterar o status de estações.");

            _logger.LogDebug("Attempting to change status for station with ID {StationId} to {NewStatus}", id, request.Status);
            var station = await _repository.GetByIdWithSpacesAsync(id);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && station.UserId != requesterId)
                throw new ForbiddenException("Você só pode alterar o status das suas próprias estações.");

            station.ChangeStatus(request.Status);

            await _repository.UpdateAsync(station);

            _logger.LogInformation("Station status changed successfully");
            return station.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to change status of station {StationId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Station with ID {StationId} not found", id);
            throw;
        }
        catch (StationException ex)
        {
            _logger.LogWarning("Business rule violation while changing station status: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while changing station status");
            throw;
        }
    }
}
