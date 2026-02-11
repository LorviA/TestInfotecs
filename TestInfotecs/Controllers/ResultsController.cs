using Microsoft.AspNetCore.Mvc;
using TestInfotecs.Dtos;
using TestInfotecs.Services;

namespace TestInfotecs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ResultsController(IResultService resultService) : ControllerBase
    {
        /// <summary>
        /// Получение списка результатов с фильтрацией
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<Models.Result>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetResults(
        [FromQuery] ResultFilterDto filter,
        CancellationToken cancellationToken = default)
        {
            try
            {
                var results = await resultService.GetFilteredResultsAsync(filter, cancellationToken);
                return Ok(results);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }
    }
}
