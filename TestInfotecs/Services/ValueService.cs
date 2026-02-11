using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.TypeConversion;
using System;
using System.Globalization;
using System.Text;
using TestInfotecs.Data;
using TestInfotecs.Dtos;
using TestInfotecs.Models;
using TestInfotecs.Repositories;
using ValidationException = TestInfotecs.Exceptions.ValidationException;

namespace TestInfotecs.Services
{
    public class ValueService(
     ApplicationDbContext context,
     IValueRepository valueRepository,
     IResultRepository resultRepository) : IValueService
    {
        private const int MinRows = 1;
        private const int MaxRows = 10_000;
        private static readonly DateTime MinDate = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime MaxDate = DateTime.UtcNow;

        public async Task<UploadResponseDto> ProcessCsvAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
                throw new ValidationException("Файл не предоставлен или пустой");

            var fileName = Path.GetFileName(file.FileName);

            var records = await ParseCsvAsync(file, cancellationToken);

            ValidateRecords(records);

            var aggregates = CalculateAggregates(records);

            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                await valueRepository.DeleteByFileNameAsync(fileName, cancellationToken);

                var values = records.Select(r => new Values
                {
                    FileName = fileName,
                    Date = r.Date,
                    ExecutionTime = r.ExecutionTime,
                    Value = r.Value
                }).ToList();

                await valueRepository.BulkInsertAsync(values, cancellationToken);

                var result = new Models.Result
                {
                    FileName = fileName,
                    FirstExecutionTime = aggregates.MinDate,
                    TimeDeltaSeconds = aggregates.TimeDeltaSeconds,
                    AvgExecutionTime = aggregates.AvgExecutionTime,
                    AvgValue = aggregates.AvgValue,
                    MedianValue = aggregates.MedianValue,
                    MaxValue = aggregates.MaxValue,
                    MinValue = aggregates.MinValue
                };

                await resultRepository.UpsertAsync(result, cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return new UploadResponseDto
                {
                    FileName = fileName,
                    ProcessedRecords = records.Count,
                    TimeDeltaSeconds = aggregates.TimeDeltaSeconds,
                    AvgExecutionTime = aggregates.AvgExecutionTime,
                    AvgValue = aggregates.AvgValue,
                    MedianValue = aggregates.MedianValue,
                    MaxValue = aggregates.MaxValue,
                    MinValue = aggregates.MinValue
                };
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        private async Task<List<CsvRecord>> ParseCsvAsync(IFormFile file, CancellationToken cancellationToken)
        {
            var records = new List<CsvRecord>();

            await using var stream = file.OpenReadStream();

            var encoding = GetEncoding(stream);
            stream.Position = 0; // Возвращаемся в начало потока

            using var reader = new StreamReader(stream, encoding, detectEncodingFromByteOrderMarks: true);
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = ";", 
                HasHeaderRecord = true,
                TrimOptions = TrimOptions.Trim,
                MissingFieldFound = null,
                BadDataFound = context =>
                {
                    if (!string.IsNullOrWhiteSpace(context.RawRecord))
                    {
                        throw new ValidationException(
                            $"Некорректные данные в строке {context.RawRecord}. Сырая строка: '{context.RawRecord}'"
                        );
                    }
                }
            });

            csv.Context.RegisterClassMap<CsvRecordMap>();

            try
            {
                var rowIndex = 0;
                await foreach (var record in csv.GetRecordsAsync<CsvRecord>(cancellationToken))
                {
                    if (rowIndex >= MaxRows)
                        throw new ValidationException($"Превышено максимальное количество строк (максимум {MaxRows})");

                    records.Add(record);
                    rowIndex++;
                }

                if (records.Count == 0)
                    throw new ValidationException("Файл не содержит данных после заголовка");

                return records;
            }
            catch (Exception ex)
            {
                var errorMessage = $"Ошибка парсинга CSV: {ex.Message}";
                if (ex.InnerException != null)
                    errorMessage += $" | Внутренняя ошибка: {ex.InnerException.Message}";

                throw new ValidationException(errorMessage);    
            }

            return records;
        }

        private static Encoding GetEncoding(Stream stream)
        {
            var buffer = new byte[4];
            var bytesRead = stream.Read(buffer, 0, 4);
            stream.Position = 0;

            // Проверяем BOM для UTF-8
            if (bytesRead >= 3 && buffer[0] == 0xEF && buffer[1] == 0xBB && buffer[2] == 0xBF)
                return Encoding.UTF8;

            // Проверяем BOM для UTF-16 LE
            if (bytesRead >= 2 && buffer[0] == 0xFF && buffer[1] == 0xFE)
                return Encoding.Unicode;

            // Проверяем BOM для UTF-16 BE
            if (bytesRead >= 2 && buffer[0] == 0xFE && buffer[1] == 0xFF)
                return Encoding.BigEndianUnicode;

            // По умолчанию - UTF-8 без BOM
            return Encoding.UTF8;
        }
        private void ValidateRecords(List<CsvRecord> records)
        {
            if (records.Count < MinRows)
                throw new ValidationException($"Недостаточно строк в файле (минимум {MinRows})");

            if (records.Count > MaxRows)
                throw new ValidationException($"Превышено максимальное количество строк (максимум {MaxRows})");

            for (int i = 0; i < records.Count; i++)
            {
                var record = records[i];
                var lineNum = i + 2;

                if (record.Date < MinDate || record.Date > MaxDate)
                    throw new ValidationException($"Недопустимая дата в строке {lineNum}: должна быть между 01.01.2000 и текущим временем");

                if (record.ExecutionTime < 0)
                    throw new ValidationException($"Время выполнения не может быть отрицательным в строке {lineNum}");

                if (record.Value < 0)
                    throw new ValidationException($"Значение показателя не может быть отрицательным в строке {lineNum}");
            }
        }

        private Aggregates CalculateAggregates(List<CsvRecord> records)
        {
            var dates = records.Select(r => r.Date).ToList();
            var executionTimes = records.Select(r => r.ExecutionTime).ToList();
            var values = records.Select(r => r.Value).ToList();

            var minDate = dates.Min();
            var maxDate = dates.Max();
            var timeDelta = (maxDate - minDate).TotalSeconds;

            return new Aggregates
            {
                MinDate = minDate,
                TimeDeltaSeconds = timeDelta,
                AvgExecutionTime = executionTimes.Average(),
                AvgValue = values.Average(),
                MedianValue = CalculateMedian(values),
                MaxValue = values.Max(),
                MinValue = values.Min()
            };
        }

        private double CalculateMedian(List<double> values)
        {
            var sorted = values.OrderBy(v => v).ToList();
            int count = sorted.Count;

            if (count % 2 == 0)
                return (sorted[count / 2 - 1] + sorted[count / 2]) / 2.0;

            return sorted[count / 2];
        }

        public async Task<List<ValueDto>> GetLatestValuesAsync(string fileName, int count = 10, CancellationToken cancellationToken = default)
        {
            var values = await valueRepository.GetLatestByFileNameAsync(fileName, count, cancellationToken);

            return values.Select(v => new ValueDto
            {
                Date = v.Date,
                ExecutionTime = v.ExecutionTime,
                Value = v.Value
            }).ToList();
        }

        private class CsvRecord
        {
            public DateTime Date { get; set; }
            public double ExecutionTime { get; set; }
            public double Value { get; set; }
        }

        private class CsvRecordMap : ClassMap<CsvRecord>
        {
            public CsvRecordMap()
            {
                Map(m => m.Date)
                    .Name("Date")
                    .TypeConverter(new DateTimeConverter());
                Map(m => m.ExecutionTime).Name("ExecutionTime");
                Map(m => m.Value).Name("Value");
            }
        }
        private class DateTimeConverter : DefaultTypeConverter
        {
            public override object? ConvertFromString(string? text, IReaderRow row, MemberMapData memberMapData)
            {
                if (string.IsNullOrWhiteSpace(text))
                    throw new ValidationException("Дата не может быть пустой");

                try
                {
                    string normalized = text.TrimEnd('Z');

                    int tIndex = normalized.IndexOf('T');
                    if (tIndex < 0)
                        throw new FormatException("Отсутствует разделитель 'T' между датой и временем");

                    string datePart = normalized.Substring(0, tIndex); // "2024-01-15"
                    string timePart = normalized.Substring(tIndex + 1); // "10-30-45.1234"

                    int firstDash = timePart.IndexOf('-');
                    int secondDash = firstDash > 0 ? timePart.IndexOf('-', firstDash + 1) : -1;

                    if (firstDash > 0 && secondDash > 0)
                    {
                        var sb = new StringBuilder(timePart);
                        sb[firstDash] = ':';
                        sb[secondDash] = ':';
                        timePart = sb.ToString();
                    }

                    normalized = $"{datePart}T{timePart}";

                    var dt = DateTime.ParseExact(
                        normalized,
                        "yyyy-MM-ddTHH:mm:ss.ffff",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal
                    );

                    return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
                }
                catch (Exception ex)
                {
                    throw new ValidationException(
                        $"Ошибка парсинга даты '{text}': {ex.Message}. " +
                        "Ожидаемый формат: ГГГГ-ММ-ДДTчч-мм-сс.ммммZ (пример: 2024-01-15T10-30-45.1234Z)"
                    );
                }
            }
        }
        private class Aggregates
        {
            public DateTime MinDate { get; set; }
            public double TimeDeltaSeconds { get; set; }
            public double AvgExecutionTime { get; set; }
            public double AvgValue { get; set; }
            public double MedianValue { get; set; }
            public double MaxValue { get; set; }
            public double MinValue { get; set; }
        }
    }
}
