using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class UpdateSpaceService
{
    private readonly ISpaceRepository _repository;
    private readonly ILogger<UpdateSpaceService> _logger;

    public UpdateSpaceService(ISpaceRepository repository, ILogger<UpdateSpaceService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<SpaceResponse> ExecuteAsync(
        long id,
        UpdateSpaceRequest request,
        long requesterId = 0,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem editar vagas.");

            _logger.LogDebug("Attempting to update parking space with ID {SpaceId}", id);
            var space = await _repository.GetByIdAsync(id);

            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && space.Station?.UserId != requesterId)
                throw new ForbiddenException("Você só pode editar vagas das suas próprias estações.");

            var normalizedCode = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(normalizedCode) && await _repository.ExistsByCodeExcludingIdAsync(normalizedCode, id))
                throw new ConflictException($"Já existe outra vaga cadastrada com o código '{normalizedCode}'.", nameof(request.Code));

            space.UpdateDetails(normalizedCode, request.SpaceType, request.AllowedVehicleType, request.HasChargingPoint);

            await _repository.UpdateAsync(space);

            _logger.LogInformation("Parking space updated successfully");
            return space.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to update space {SpaceId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Parking space with ID {SpaceId} not found", id);
            throw;
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while updating parking space: {Message}", ex.Message);
            throw;
        }
        catch (SpaceException ex)
        {
            _logger.LogWarning("Business rule violation while updating parking space: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while updating the parking space");
            throw;
        }
    }
}
