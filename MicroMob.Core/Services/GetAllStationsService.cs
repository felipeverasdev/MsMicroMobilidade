using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class GetAllStationsService
{
    private readonly IStationRepository _repository;
    private readonly ILogger<GetAllStationsService> _logger;

    public GetAllStationsService(IStationRepository repository, ILogger<GetAllStationsService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<PaginationResponse<StationResponse>> ExecuteAsync(PaginationRequest? pagination = null, CancellationToken ct = default)
    {
        try
        {
            var effectivePagination = pagination ?? new PaginationRequest();

            _logger.LogDebug("Fetching all stations, Page={Page}, PageSize={PageSize}", effectivePagination.Page, effectivePagination.PageSize);

            var (stations, totalCount) = await _repository.GetAllAsync(effectivePagination, ct);
            var mapped = stations.Select(station => station.ToResponse()).ToList();

            return new PaginationResponse<StationResponse>(mapped, effectivePagination.Page, effectivePagination.PageSize, totalCount);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching stations");
            throw;
        }
    }
}
