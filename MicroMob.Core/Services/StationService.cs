using System.Text;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class StationService
{
    private readonly IStationRepository _stationRepository;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<StationService> _logger;

    public StationService(IStationRepository stationRepository, IUserRepository userRepository, ILogger<StationService> logger)
    {
        _stationRepository = stationRepository;
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<StationResponse> CreateAsync(CreateStationRequest request, long requesterId = 0, UserRole requesterRole = UserRole.Admin)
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
            _logger.LogWarning("User with ID {UserId} not found while creating station", request?.UserId);
            throw;
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while creating station: {Message}", ex.Message);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("User rule violation while creating station for user {UserId} on field {Field}", request?.UserId, ex.ParamName);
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

    public async Task<PaginationResponse<StationResponse>> GetAllAsync(PaginationRequest? pagination = null, StationStatus? status = null,
        string? search = null, bool? hasAvailableSpaces = null, bool? hasOccupiedSpaces = null, CancellationToken ct = default)
    {
        try
        {
            if (status.HasValue && (!Enum.IsDefined(status.Value) || status.Value == StationStatus.None))
                throw new StationException("O status informado no filtro é inválido.", nameof(status));

            var effectivePagination = pagination ?? new PaginationRequest();

            _logger.LogDebug("Fetching all stations, Page={Page}, PageSize={PageSize}, Status={Status}", effectivePagination.Page, effectivePagination.PageSize, status);

            var (stations, totalCount) = await _stationRepository.GetAllAsync(effectivePagination, status, search, hasAvailableSpaces, hasOccupiedSpaces, ct);
            var mapped = stations.Select(station => station.ToResponse()).ToList();

            return new PaginationResponse<StationResponse>(mapped, effectivePagination.Page, effectivePagination.PageSize, totalCount);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (StationException ex)
        {
            _logger.LogWarning("Invalid filter while fetching stations on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching stations");
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(PaginationRequest? pagination = null, bool exportAll = false, StationStatus? status = null,
        string? search = null, bool? hasAvailableSpaces = null, bool? hasOccupiedSpaces = null, CancellationToken ct = default)
    {
        try
        {
            if (status.HasValue && (!Enum.IsDefined(status.Value) || status.Value == StationStatus.None))
                throw new StationException("O status informado no filtro é inválido.", nameof(status));

            _logger.LogDebug("Exporting stations CSV with ExportAll={ExportAll}, Status={Status}", exportAll, status);

            var stations = exportAll
                ? await _stationRepository.GetAllForExportAsync(status, search, hasAvailableSpaces, hasOccupiedSpaces, ct)
                : (await _stationRepository.GetAllAsync(pagination ?? new PaginationRequest(), status, search, hasAvailableSpaces, hasOccupiedSpaces, ct)).Items;

            var builder = new StringBuilder();
            builder.AppendLine(CsvHelper.BuildLine("Nome", "Operador", "Status", "Vagas Livres", "Vagas Cadastradas", "Capacidade Total", "Horário", "Endereço"));

            foreach (var station in stations)
            {
                var schedule = station.Is24Hours ? "24 horas" : $"{station.OpeningTime} - {station.ClosingTime}";
                builder.AppendLine(CsvHelper.BuildLine(station.Name, station.User?.FullName ?? "Desconhecido", station.Status, station.AvailableSpacesCount, station.RegisteredSpacesCount, station.TotalCapacity, schedule, station.Address.ToString()));
            }

            return CsvHelper.ToUtf8Bytes(builder);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (StationException ex)
        {
            _logger.LogWarning("Invalid filter while exporting stations CSV on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while exporting stations CSV");
            throw;
        }
    }

    public async Task<StationResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Attempting to fetch station with ID {StationId}", id);
            var station = await _stationRepository.GetByIdWithSpacesAsync(id, ct);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{id}'.", nameof(id));

            return station.ToResponse();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Station with ID {StationId} not found", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching station with ID {StationId}", id);
            throw;
        }
    }

    public async Task<StationResponse> UpdateAsync(long id, UpdateStationRequest request, long requesterId = 0,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem editar estações.");

            _logger.LogDebug("Attempting to update station with ID {StationId}", id);
            var station = await _stationRepository.GetByIdWithSpacesAsync(id);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && station.UserId != requesterId)
                throw new ForbiddenException("Você só pode editar as suas próprias estações.");

            var normalizedName = request.Name?.Trim() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(normalizedName) && await _stationRepository.ExistsByNameExcludingIdAsync(normalizedName, id))
                throw new ConflictException($"Já existe outra estação cadastrada com o nome '{normalizedName}'.", nameof(request.Name));

            if (request.Address is null)
                throw new StationException("O endereço da estação é obrigatório.", nameof(request.Address));

            station.UpdateDetails(request.Name ?? string.Empty, request.Address.ToDomain(), request.TotalCapacity, request.Is24Hours,
                request.OpeningTime, request.ClosingTime, request.ReferencePoint);

            await _stationRepository.UpdateAsync(station);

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

    public async Task<StationResponse> ChangeStatusAsync(long id, UpdateStationStatusRequest request, long requesterId = 0,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem alterar o status de estações.");

            _logger.LogDebug("Attempting to change status for station with ID {StationId} to {NewStatus}", id, request.Status);
            var station = await _stationRepository.GetByIdWithSpacesAsync(id);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && station.UserId != requesterId)
                throw new ForbiddenException("Você só pode alterar o status das suas próprias estações.");

            station.ChangeStatus(request.Status);

            await _stationRepository.UpdateAsync(station);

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

    public async Task DeleteAsync(long id, long requesterId = 0, UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem excluir estações.");

            _logger.LogDebug("Attempting to delete station with ID {StationId}", id);
            var station = await _stationRepository.GetByIdWithSpacesAsync(id);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && station.UserId != requesterId)
                throw new ForbiddenException("Você só pode excluir as suas próprias estações.");

            station.Deactivate();

            await _stationRepository.UpdateAsync(station);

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
