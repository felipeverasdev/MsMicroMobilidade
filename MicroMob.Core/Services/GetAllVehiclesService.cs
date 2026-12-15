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

    public async Task<IEnumerable<VehicleResponse>> ExecuteAsync(
        VehicleType? category = null,
        VehicleStatus? status = null,
        bool? isElectric = null)
    {
        try
        {
            if (category.HasValue && !Enum.IsDefined(category.Value))
                throw new VehicleException("A categoria informada para filtro é inválida.", nameof(category));

            if (status.HasValue && !Enum.IsDefined(status.Value))
                throw new VehicleException("O status informado para filtro é inválido.", nameof(status));

            _logger.LogDebug("Fetching vehicles with filters Category={Category}, Status={Status}, IsElectric={IsElectric}", category, status, isElectric);

            var vehicles = await _repository.GetAllAsync(category, status, isElectric);
            return vehicles.Select(vehicle => vehicle.ToResponse());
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
