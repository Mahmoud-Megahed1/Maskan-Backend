using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Maskan.API.Data;

namespace Maskan.API.Controllers
{
    [EnableRateLimiting("health")]
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class HealthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private static readonly object CacheLock = new();
        private static DateTime _lastAiCheckUtc = DateTime.MinValue;
        private static bool _lastAiOk;

        public HealthController(ApplicationDbContext context, IHttpClientFactory httpClientFactory)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<ActionResult> GetHealth(CancellationToken cancellationToken)
        {
            var dbOk = await _context.Database.CanConnectAsync(cancellationToken);
            var aiOk = await CheckAiHealthAsync(cancellationToken);

            var payload = new
            {
                status = dbOk ? "ok" : "degraded",
                database = dbOk ? "connected" : "unavailable",
                aiService = aiOk ? "connected" : "fallback"
            };

            return dbOk ? Ok(payload) : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
        }

        private async Task<bool> CheckAiHealthAsync(CancellationToken cancellationToken)
        {
            lock (CacheLock)
            {
                if (DateTime.UtcNow - _lastAiCheckUtc < TimeSpan.FromSeconds(10))
                {
                    return _lastAiOk;
                }
            }

            bool ok;
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(2));
                var client = _httpClientFactory.CreateClient("MaskanAI");
                using var res = await client.GetAsync("/health", cts.Token);
                ok = res.IsSuccessStatusCode;
            }
            catch
            {
                ok = false;
            }

            lock (CacheLock)
            {
                _lastAiCheckUtc = DateTime.UtcNow;
                _lastAiOk = ok;
            }
            return ok;
        }
    }
}
