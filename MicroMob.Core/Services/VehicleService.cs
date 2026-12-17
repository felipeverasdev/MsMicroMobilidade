using System.Text;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class VehicleService
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly ILogger<VehicleService> _logger;

    public VehicleService(IVehicleRepository vehicleRepository, ILogger<VehicleService> logger)
    {
        _vehicleRepository = vehicleRepository;
        _logger = logger;
    }

    public async Task<VehicleResponse> CreateAsync(CreateVehicleRequest request)
    {
        try
        {
            if (request is null)
                throw new VehicleException("Os dados do veículo são obrigatórios.", nameof(request));

            var normalizedSerialCode = request.SerialCode?.Trim().ToUpperInvariant() ?? string.Empty;
            _logger.LogDebug("Attempting to create vehicle with serial code {SerialCode}", normalizedSerialCode);

            if (!string.IsNullOrWhiteSpace(normalizedSerialCode) && await _vehicleRepository.ExistsBySerialCodeAsync(normalizedSerialCode))
                throw new ConflictException($"Já existe um veículo cadastrado com o código de série '{normalizedSerialCode}'.", nameof(request.SerialCode));

            var vehicle = new Vehicle(request.Category, request.Model, normalizedSerialCode, request.IsElectric, request.BatteryLevel);

            await _vehicleRepository.AddAsync(vehicle);

            _logger.LogInformation("Vehicle created successfully with ID {VehicleId}", vehicle.Id);
            return vehicle.ToResponse();
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while creating vehicle: {Message}", ex.Message);
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Business rule violation while creating vehicle on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while creating the vehicle");
            throw;
        }
    }

    public async Task<PaginationResponse<VehicleResponse>> GetAllAsync(PaginationRequest? pagination = null, VehicleType? category = null,
        VehicleStatus? status = null, bool? isElectric = null, long? customerViewerId = null, string? search = null, CancellationToken ct = default)
    {
        try
        {
            if (category.HasValue && !Enum.IsDefined(category.Value))
                throw new VehicleException("A categoria informada para filtro é inválida.", nameof(category));

            if (status.HasValue && !Enum.IsDefined(status.Value))
                throw new VehicleException("O status informado para filtro é inválido.", nameof(status));

            var effectivePagination = pagination ?? new PaginationRequest();

            _logger.LogDebug("Fetching vehicles with filters Category={Category}, Status={Status}, IsElectric={IsElectric}, Page={Page}, PageSize={PageSize}", category, status, isElectric, effectivePagination.Page, effectivePagination.PageSize);

            var (vehicles, totalCount) = await _vehicleRepository.GetAllAsync(effectivePagination, category, status, isElectric, customerViewerId, search, ct);
            var mapped = vehicles.Select(vehicle => vehicle.ToResponse()).ToList();

            return new PaginationResponse<VehicleResponse>(mapped, effectivePagination.Page, effectivePagination.PageSize, totalCount);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Invalid filter while fetching vehicles on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching vehicles");
            throw;
        }
    }

    public async Task<byte[]> ExportCsvAsync(PaginationRequest? pagination = null, bool exportAll = false, VehicleType? category = null,
        VehicleStatus? status = null, bool? isElectric = null, string? search = null, CancellationToken ct = default)
    {
        try
        {
            if (category.HasValue && !Enum.IsDefined(category.Value))
                throw new VehicleException("A categoria informada para filtro é inválida.", nameof(category));

            if (status.HasValue && !Enum.IsDefined(status.Value))
                throw new VehicleException("O status informado para filtro é inválido.", nameof(status));

            _logger.LogDebug("Exporting vehicles CSV with ExportAll={ExportAll}, Category={Category}, Status={Status}, IsElectric={IsElectric}", exportAll, category, status, isElectric);

            var vehicles = exportAll
                ? await _vehicleRepository.GetAllForExportAsync(category, status, isElectric, search, ct)
                : (await _vehicleRepository.GetAllAsync(pagination ?? new PaginationRequest(), category, status, isElectric, null, search, ct)).Items;

            var builder = new StringBuilder();
            builder.AppendLine(CsvHelper.BuildLine("Modelo", "Número de Série", "Categoria", "Elétrico", "Bateria (%)", "Status", "Vaga Atual"));

            foreach (var vehicle in vehicles)
            {
                var electric = vehicle.IsElectric ? "Sim" : "Não";
                var battery = vehicle.BatteryLevel?.ToString() ?? string.Empty;
                var currentSpace = vehicle.CurrentSpace?.Code ?? string.Empty;

                builder.AppendLine(CsvHelper.BuildLine(vehicle.Model, vehicle.SerialCode, vehicle.Category, electric, battery, vehicle.Status, currentSpace));
            }

            return CsvHelper.ToUtf8Bytes(builder);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Invalid filter while exporting vehicles CSV on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while exporting vehicles CSV");
            throw;
        }
    }

    public async Task<VehicleResponse> GetByIdAsync(long id, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Fetching vehicle with ID {VehicleId}", id);
            var vehicle = await _vehicleRepository.GetByIdAsync(id, ct);

            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{id}'.", nameof(id));

            return vehicle.ToResponse();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Vehicle with ID {VehicleId} not found", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching vehicle with ID {VehicleId}", id);
            throw;
        }
    }

    public async Task<VehicleResponse> UpdateAsync(long id, UpdateVehicleRequest request)
    {
        try
        {
            if (request is null)
                throw new VehicleException("Os dados para atualização do veículo são obrigatórios.", nameof(request));

            _logger.LogDebug("Attempting to update vehicle with ID {VehicleId}", id);
            var vehicle = await _vehicleRepository.GetByIdAsync(id);

            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{id}'.", nameof(id));

            var normalizedSerialCode = request.SerialCode?.Trim().ToUpperInvariant() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(normalizedSerialCode) && await _vehicleRepository.ExistsBySerialCodeExcludingIdAsync(normalizedSerialCode, id))
                throw new ConflictException($"Já existe outro veículo cadastrado com o código de série '{normalizedSerialCode}'.", nameof(request.SerialCode));

            vehicle.UpdateDetails(request.Category, request.Model, normalizedSerialCode, request.IsElectric, request.BatteryLevel);

            await _vehicleRepository.UpdateAsync(vehicle);

            _logger.LogInformation("Vehicle with ID {VehicleId} updated successfully", id);
            return vehicle.ToResponse();
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Vehicle with ID {VehicleId} not found", id);
            throw;
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while updating vehicle {VehicleId}: {Message}", id, ex.Message);
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Business rule violation while updating vehicle {VehicleId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while updating vehicle with ID {VehicleId}", id);
            throw;
        }
    }

    public async Task<VehicleResponse> ChangeStatusAsync(long id, UpdateVehicleStatusRequest request)
    {
        try
        {
            if (request is null)
                throw new VehicleException("Os dados de status do veículo são obrigatórios.", nameof(request));

            _logger.LogDebug("Attempting to change status for vehicle {VehicleId} to {NewStatus}", id, request.Status);
            var vehicle = await _vehicleRepository.GetByIdAsync(id);

            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{id}'.", nameof(id));

            var previousStatus = vehicle.Status;
            vehicle.ChangeStatus(request.Status);

            if (vehicle.Status != previousStatus)
            {
                await _vehicleRepository.UpdateAsync(vehicle);
                _logger.LogInformation("Vehicle {VehicleId} status changed from {PreviousStatus} to {NewStatus}", id, previousStatus, vehicle.Status);
            }

            return vehicle.ToResponse();
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Vehicle with ID {VehicleId} not found", id);
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Business rule violation while changing status for vehicle {VehicleId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while changing status for vehicle with ID {VehicleId}", id);
            throw;
        }
    }

    public async Task DeleteAsync(long id)
    {
        try
        {
            _logger.LogDebug("Attempting to delete vehicle with ID {VehicleId}", id);
            var vehicle = await _vehicleRepository.GetByIdAsync(id);

            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{id}'.", nameof(id));

            vehicle.Deactivate();

            await _vehicleRepository.UpdateAsync(vehicle);

            _logger.LogInformation("Vehicle with ID {VehicleId} deactivated successfully", id);
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Vehicle with ID {VehicleId} not found", id);
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Business rule violation while deleting vehicle {VehicleId}: {Message}", id, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while deleting vehicle with ID {VehicleId}", id);
            throw;
        }
    }
}
