using Microsoft.AspNetCore.Mvc;
using TestInfotecs.Dtos;
using TestInfotecs.Services;
using TestInfotecs.Exceptions;

namespace TestInfotecs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ValuesController(IValueService valueService) : ControllerBase
    {
        /// <summary>
        /// Загрузка и обработка CSV файла
        /// </summary>
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(UploadResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UploadCsv([FromForm] UploadRequest request, CancellationToken cancellationToken = default)
        {
            try
            {
                var result = await valueService.ProcessCsvAsync(request.File, cancellationToken);
                return Ok(result);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    $"Ошибка обработки файла: {ex.Message}");
            }
        }

        /// <summary>
        /// Получение последних значений по имени файла
        /// </summary>
        [HttpGet("latest/{fileName}")]
        [ProducesResponseType(typeof(List<ValueDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetLatestValues(
            [FromRoute] string fileName,
            [FromQuery] int count = 10,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var values = await valueService.GetLatestValuesAsync(fileName, count, cancellationToken);
                return Ok(values);
            }
            catch (ValidationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }
    }
}
