using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Maskan.API.Data;

namespace Maskan.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class HealthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;

        public HealthController(ApplicationDbContext context, IHttpClientFactory httpClientFactory)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<ActionResult> GetHealth(CancellationToken cancellationToken)
        {
            var dbOk = await _context.Database.CanConnectAsync(cancellationToken);
            var aiOk = false;
            try
            {
                var client = _httpClientFactory.CreateClient("MaskanAI");
                using var res = await client.GetAsync("/health", cancellationToken);
                aiOk = res.IsSuccessStatusCode;
            }
            catch
            {
                aiOk = false;
            }

            return Ok(new
            {
                status = dbOk ? "ok" : "degraded",
                database = dbOk ? "connected" : "unavailable",
                aiService = aiOk ? "connected" : "fallback"
            });
        }
    }
}
