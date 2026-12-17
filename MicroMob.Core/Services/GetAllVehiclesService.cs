using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class GetAllVehiclesService
{
    private readonly IVehicleRepository _repository;
    private readonly ILogger<GetAllVehiclesService> _logger;

    public GetAllVehiclesService(IVehicleRepository repository, ILogger<GetAllVehiclesService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<PaginationResponse<VehicleResponse>> ExecuteAsync(
        PaginationRequest? pagination = null,
        VehicleType? category = null,
        VehicleStatus? status = null,
        bool? isElectric = null,
        long? customerViewerId = null,
        CancellationToken ct = default)
    {
        try
        {
            if (category.HasValue && !Enum.IsDefined(category.Value))
                throw new VehicleException("A categoria informada para filtro é inválida.", nameof(category));

            if (status.HasValue && !Enum.IsDefined(status.Value))
                throw new VehicleException("O status informado para filtro é inválido.", nameof(status));

            var effectivePagination = pagination ?? new PaginationRequest();

            _logger.LogDebug("Fetching vehicles with filters Category={Category}, Status={Status}, IsElectric={IsElectric}, Page={Page}, PageSize={PageSize}", category, status, isElectric, effectivePagination.Page, effectivePagination.PageSize);

            var (vehicles, totalCount) = await _repository.GetAllAsync(effectivePagination, category, status, isElectric, customerViewerId, ct);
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
}
