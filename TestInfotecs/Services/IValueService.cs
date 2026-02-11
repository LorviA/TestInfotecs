using TestInfotecs.Dtos;

namespace TestInfotecs.Services
{
    public interface IValueService
    {
        Task<UploadResponseDto> ProcessCsvAsync(IFormFile file, CancellationToken cancellationToken = default);
        Task<List<ValueDto>> GetLatestValuesAsync(string fileName, int count = 10, CancellationToken cancellationToken = default);
    }
}
