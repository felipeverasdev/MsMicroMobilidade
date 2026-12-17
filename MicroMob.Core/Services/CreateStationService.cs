using MicroMob.Core.Domain.Enums;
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

    public async Task<StationResponse> ExecuteAsync(
        CreateStationRequest request,
        long requesterId = 0,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (request is null)
                throw new StationException("Os dados da estação são obrigatórios.", nameof(request));

            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem cadastrar estações.");

            long ownerId;
            if (requesterRole == UserRole.Operator)
            {
                if (request.UserId > 0 && request.UserId != requesterId)
                    throw new ForbiddenException("Operadores só podem cadastrar estações vinculadas à própria conta.");

                ownerId = requesterId;
            }
            else
            {
                ownerId = request.UserId;
            }

            var normalizedName = request.Name?.Trim() ?? string.Empty;
            _logger.LogDebug("Attempting to create station with name {StationName} for user ID {UserId}", normalizedName, ownerId);

            if (ownerId <= 0)
                throw new StationException("A estação deve estar vinculada a um operador válido.", nameof(request.UserId));

            if (!string.IsNullOrWhiteSpace(normalizedName) && await _stationRepository.ExistsByNameAsync(normalizedName))
                throw new ConflictException($"Já existe uma estação com o nome '{normalizedName}'.", nameof(request.Name));

            var user = await _userRepository.GetByIdWithStationsAsync(ownerId);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{ownerId}'.", nameof(request.UserId));

            if (user.Role == UserRole.Admin)
                throw new StationException("O administrador principal não pode ser vinculado a estações.", nameof(request.UserId));

            if (user.Role != UserRole.Operator)
                throw new StationException("A estação deve estar vinculada a um operador ativo.", nameof(request.UserId));

            var effectiveRequest = request with { UserId = ownerId };
            var station = effectiveRequest.ToDomain();

            user.AddStation(station);

            await _stationRepository.AddAsync(station);

            _logger.LogInformation("Station created successfully for user ID {UserId}", ownerId);
            return station.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to create station without permission", requesterId);
            throw;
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
