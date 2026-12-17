using System.Text;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class SpaceService
{
    private readonly ISpaceRepository _spaceRepository;
    private readonly IStationRepository _stationRepository;
    private readonly IVehicleRepository _vehicleRepository;
    private readonly ILogger<SpaceService> _logger;

    public SpaceService(ISpaceRepository spaceRepository, IStationRepository stationRepository, IVehicleRepository vehicleRepository,
        ILogger<SpaceService> logger)
    {
        _spaceRepository = spaceRepository;
        _stationRepository = stationRepository;
        _vehicleRepository = vehicleRepository;
        _logger = logger;
    }

    public async Task<SpaceResponse> CreateAsync(CreateSpaceRequest request, long requesterId = 0, UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem cadastrar vagas.");

            var normalizedCode = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;
            _logger.LogDebug("Attempting to create parking space with code {SpaceCode} for station ID {StationId}", normalizedCode, request.StationId);

            if (!string.IsNullOrWhiteSpace(normalizedCode) && await _spaceRepository.ExistsByCodeAsync(normalizedCode))
                throw new ConflictException($"Já existe uma vaga cadastrada com o código '{normalizedCode}'.", nameof(request.Code));

            var station = await _stationRepository.GetByIdWithSpacesAsync(request.StationId);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{request.StationId}'.", nameof(request.StationId));

            if (requesterRole == UserRole.Operator && station.UserId != requesterId)
                throw new ForbiddenException("Você só pode cadastrar vagas nas suas próprias estações.");

            var space = new Space(request.StationId, normalizedCode, request.SpaceType, request.AllowedVehicleType, request.HasChargingPoint);

            station.AddSpace(space);

            await _spaceRepository.AddAsync(space);

            _logger.LogInformation("Parking space created successfully");
            return space.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to create space in station {StationId} without permission", requesterId, request.StationId);
            throw;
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

    public async Task<PaginationResponse<SpaceResponse>> GetAllAsync(PaginationRequest? pagination = null, long? stationId = null,
        SpaceType? spaceType = null, bool? isOccupied = null, string? search = null, CancellationToken ct = default)
    {
        try
        {
            if (spaceType.HasValue && !Enum.IsDefined(spaceType.Value))
                throw new SpaceException("O tipo de vaga informado no filtro é inválido.", nameof(spaceType));

            var effectivePagination = pagination ?? new PaginationRequest();

            _logger.LogDebug("Fetching all parking spaces (StationId: {StationId}, SpaceType: {SpaceType}, IsOccupied: {IsOccupied}), Page={Page}, PageSize={PageSize}", stationId, spaceType, isOccupied, effectivePagination.Page, effectivePagination.PageSize);

            var (spaces, totalCount) = await _spaceRepository.GetAllAsync(effectivePagination, stationId, spaceType, isOccupied, search, ct);
            var mapped = spaces.Select(space => space.ToResponse()).ToList();

            return new PaginationResponse<SpaceResponse>(mapped, effectivePagination.Page, effectivePagination.PageSize, totalCount);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (SpaceException ex)
        {
            _logger.LogWarning("Invalid filter while fetching parking spaces on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching parking spaces");
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(PaginationRequest? pagination = null, bool exportAll = false, long? stationId = null,
        SpaceType? spaceType = null, bool? isOccupied = null, string? search = null, CancellationToken ct = default)
    {
        try
        {
            if (spaceType.HasValue && !Enum.IsDefined(spaceType.Value))
                throw new SpaceException("O tipo de vaga informado no filtro é inválido.", nameof(spaceType));

            _logger.LogDebug("Exporting parking spaces CSV (ExportAll: {ExportAll}, StationId: {StationId}, SpaceType: {SpaceType}, IsOccupied: {IsOccupied})", exportAll, stationId, spaceType, isOccupied);

            var spaces = exportAll
                ? await _spaceRepository.GetAllForExportAsync(stationId, spaceType, isOccupied, search, ct)
                : (await _spaceRepository.GetAllAsync(pagination ?? new PaginationRequest(), stationId, spaceType, isOccupied, search, ct)).Items;

            var builder = new StringBuilder();
            builder.AppendLine(CsvHelper.BuildLine("Estação", "Código", "Tipo", "Veículo Permitido", "Ponto de Recarga", "Situação", "Veículo Estacionado"));

            foreach (var space in spaces)
            {
                var allowed = space.SpaceType == SpaceType.Shared ? "Todos" : space.AllowedVehicleType?.ToString() ?? string.Empty;
                var charging = space.HasChargingPoint ? "Sim" : "Não";
                var status = space.IsOccupied ? "Ocupada" : "Livre";
                var parked = space.ParkedVehicle is not null ? $"{space.ParkedVehicle.Model} ({space.ParkedVehicle.SerialCode})" : string.Empty;

                builder.AppendLine(CsvHelper.BuildLine(space.Station?.Name ?? "Desconhecida", space.Code, space.SpaceType, allowed, charging, status, parked));
            }

            return CsvHelper.ToUtf8Bytes(builder);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (SpaceException ex)
        {
            _logger.LogWarning("Invalid filter while exporting parking spaces CSV on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while exporting parking spaces CSV");
            throw;
        }
    }

    public async Task<SpaceResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Attempting to fetch parking space with ID {SpaceId}", id);
            var space = await _spaceRepository.GetByIdAsync(id, ct);

            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            return space.ToResponse();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Parking space with ID {SpaceId} not found", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching parking space with ID {SpaceId}", id);
            throw;
        }
    }

    public async Task<SpaceResponse> UpdateAsync(long id, UpdateSpaceRequest request, long requesterId = 0, UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem editar vagas.");

            _logger.LogDebug("Attempting to update parking space with ID {SpaceId}", id);
            var space = await _spaceRepository.GetByIdAsync(id);

            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && space.Station?.UserId != requesterId)
                throw new ForbiddenException("Você só pode editar vagas das suas próprias estações.");

            var normalizedCode = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(normalizedCode) && await _spaceRepository.ExistsByCodeExcludingIdAsync(normalizedCode, id))
                throw new ConflictException($"Já existe outra vaga cadastrada com o código '{normalizedCode}'.", nameof(request.Code));

            space.UpdateDetails(normalizedCode, request.SpaceType, request.AllowedVehicleType, request.HasChargingPoint);

            await _spaceRepository.UpdateAsync(space);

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

    public async Task<SpaceResponse> OccupyAsync(long id, OccupySpaceRequest request, long requesterId = 0, UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (request is null)
                throw new SpaceException("Os dados para ocupação da vaga são obrigatórios.", nameof(request));

            _logger.LogDebug("Vehicle {VehicleId} attempting to occupy parking space with ID {SpaceId}", request.VehicleId, id);

            var space = await _spaceRepository.GetByIdAsync(id);
            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && space.Station?.UserId != requesterId)
                throw new ForbiddenException("Você só pode ocupar vagas das suas próprias estações.");

            var vehicle = await _vehicleRepository.GetByIdAsync(request.VehicleId);
            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{request.VehicleId}'.", nameof(request.VehicleId));

            if (requesterRole == UserRole.Customer)
            {
                if (vehicle.CurrentUserId != requesterId || vehicle.Status != VehicleStatus.InUse)
                    throw new ForbiddenException("Você só pode devolver o veículo que está atualmente em seu uso.");
            }
            else if (requesterRole == UserRole.Operator)
            {
                if (vehicle.CurrentUserId.HasValue || vehicle.Status == VehicleStatus.InUse)
                    throw new SpaceException("Não é possível estacionar um veículo que está em uso por um cliente.");
            }

            space.Occupy(vehicle);

            await _spaceRepository.UpdateAsync(space);

            _logger.LogInformation("Parking space {SpaceId} occupied by vehicle {VehicleId}", id, vehicle.Id);
            return space.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to occupy space {SpaceId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException ex)
        {
            _logger.LogWarning("Resource not found while occupying parking space {SpaceId}: {Message}", id, ex.Message);
            throw;
        }
        catch (SpaceException ex)
        {
            _logger.LogWarning("Business rule violation while occupying parking space: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while occupying the parking space");
            throw;
        }
    }

    public async Task<SpaceResponse> ReleaseAsync(long id, long requesterId = 0, UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            _logger.LogDebug("Attempting to release parking space with ID {SpaceId}", id);
            var space = await _spaceRepository.GetByIdAsync(id);

            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Customer)
            {
                if (await _vehicleRepository.ExistsByCurrentUserIdAsync(requesterId))
                    throw new SpaceException("Você já possui um veículo em uso. Devolva-o antes de retirar outro.");

                space.ReleaseForCustomer(requesterId);
            }
            else if (requesterRole == UserRole.Operator)
            {
                if (space.Station?.UserId != requesterId)
                    throw new ForbiddenException("Você só pode liberar vagas das suas próprias estações.");

                space.Release();
            }
            else
            {
                space.Release();
            }

            await _spaceRepository.UpdateAsync(space);

            _logger.LogInformation("Parking space released successfully");
            return space.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to release space {SpaceId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Parking space with ID {SpaceId} not found", id);
            throw;
        }
        catch (SpaceException ex)
        {
            _logger.LogWarning("Business rule violation while releasing parking space: {Message}", ex.Message);
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Vehicle rule violation while releasing parking space: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while releasing the parking space");
            throw;
        }
    }

    public async Task DeleteAsync(long id, long requesterId = 0, UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (requesterRole == UserRole.Customer)
                throw new ForbiddenException("Apenas administradores e operadores podem excluir vagas.");

            _logger.LogDebug("Attempting to delete parking space with ID {SpaceId}", id);
            var space = await _spaceRepository.GetByIdAsync(id);

            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && space.Station?.UserId != requesterId)
                throw new ForbiddenException("Você só pode excluir vagas das suas próprias estações.");

            space.Deactivate();

            await _spaceRepository.UpdateAsync(space);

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
