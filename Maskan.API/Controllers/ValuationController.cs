using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Maskan.API.DTOs.Valuation;
using Maskan.API.Services;

namespace Maskan.API.Controllers
{
    [Authorize]
    [EnableRateLimiting("valuation")]
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ValuationController : ControllerBase
    {
        private readonly IValuationService _valuationService;

        public ValuationController(IValuationService valuationService) => _valuationService = valuationService;

        [HttpPost("predict")]
        [ProducesResponseType(typeof(ValuationResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ValuationResultDto>> Predict([FromBody] ValuationRequestDto request, CancellationToken cancellationToken)
        {
            var result = await _valuationService.PredictAsync(request, cancellationToken);
            return Ok(result);
        }
    }
}
