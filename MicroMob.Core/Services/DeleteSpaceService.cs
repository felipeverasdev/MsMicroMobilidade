using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models.Exceptions;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class DeleteSpaceService
{
    private readonly ISpaceRepository _repository;
    private readonly ILogger<DeleteSpaceService> _logger;

    public DeleteSpaceService(ISpaceRepository repository, ILogger<DeleteSpaceService> logger)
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
                throw new ForbiddenException("Apenas administradores e operadores podem excluir vagas.");

            _logger.LogDebug("Attempting to delete parking space with ID {SpaceId}", id);
            var space = await _repository.GetByIdAsync(id);

            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && space.Station?.UserId != requesterId)
                throw new ForbiddenException("Você só pode excluir vagas das suas próprias estações.");

            space.Deactivate();

            await _repository.UpdateAsync(space);

            _logger.LogInformation("Parking space deleted successfully");
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to delete space {SpaceId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Parking space with ID {SpaceId} not found", id);
            throw;
        }
        catch (SpaceException ex)
        {
            _logger.LogWarning("Business rule violation while deleting parking space: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while deleting the parking space");
            throw;
        }
    }
}
