using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class GetAllSpacesService
{
    private readonly ISpaceRepository _repository;
    private readonly ILogger<GetAllSpacesService> _logger;

    public GetAllSpacesService(ISpaceRepository repository, ILogger<GetAllSpacesService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<PaginationResponse<SpaceResponse>> ExecuteAsync(
        PaginationRequest? pagination = null,
        long? stationId = null,
        CancellationToken ct = default)
    {
        try
        {
            var effectivePagination = pagination ?? new PaginationRequest();

            _logger.LogDebug("Fetching all parking spaces (StationId: {StationId}), Page={Page}, PageSize={PageSize}", stationId, effectivePagination.Page, effectivePagination.PageSize);

            var (spaces, totalCount) = await _repository.GetAllAsync(effectivePagination, stationId, ct);
            var mapped = spaces.Select(space => space.ToResponse()).ToList();

            return new PaginationResponse<SpaceResponse>(mapped, effectivePagination.Page, effectivePagination.PageSize, totalCount);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching parking spaces");
            throw;
        }
    }
}
