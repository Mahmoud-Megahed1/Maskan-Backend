using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging; 
namespace Maskan.API.Common.Filters
{
    public class PerformanceLogFilter : IAsyncActionFilter
    {
        private readonly ILogger<PerformanceLogFilter> _logger; 
        public PerformanceLogFilter(ILogger<PerformanceLogFilter> logger)
        {
            _logger = logger;
        }
        public async Task OnActionExecutionAsync (ActionExecutingContext context , ActionExecutionDelegate next)
        {
            var stopwatch = Stopwatch.StartNew();
            var resultContext = await next();
            stopwatch.Stop();
            var elapsedMs = stopwatch.ElapsedMilliseconds;
            if (elapsedMs > 500)
            {
                _logger.LogWarning("[PERFORMANCE WARNING] Action {Action} took {Elapsed} ms to execute.", context.ActionDescriptor.DisplayName, elapsedMs); 
            }
        }
    }
}