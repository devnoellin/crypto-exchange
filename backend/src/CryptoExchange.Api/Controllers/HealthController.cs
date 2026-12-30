using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CryptoExchange.Application.Common;
using CryptoExchange.Application.Ports;
using CryptoExchange.Domain.Common;

namespace CryptoExchange.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
[AllowAnonymous]
public sealed class HealthController : ControllerBase
{
    private readonly IDatabaseHealthChecker _databaseHealthChecker;
    private readonly TimeProvider _timeProvider;

    public HealthController(
        IDatabaseHealthChecker databaseHealthChecker,
        TimeProvider timeProvider)
    {
        _databaseHealthChecker = databaseHealthChecker;
        _timeProvider = timeProvider;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<object>>> CheckAsync(CancellationToken cancellationToken)
    {
        bool isDatabaseReachable = await _databaseHealthChecker.CanConnectAsync(cancellationToken);

        if (!isDatabaseReachable)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                ApiResponse<object>.Fail(ErrorCodes.InternalError, "PostgreSQL 資料庫連線異常"));
        }

        return Ok(ApiResponse<object>.Ok(new
        {
            status = "Healthy",
            database = "Connected",
            timestamp = _timeProvider.GetUtcNow()
        }));
    }
}
