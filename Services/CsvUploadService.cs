using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using TimescaleCsvApi.Domain;
using TimescaleCsvApi.Dtos;
using TimescaleCsvApi.Infrastructure;

namespace TimescaleCsvApi.Services;

public interface ICsvUploadService
{
	Task UploadAsync(IFormFile file, CancellationToken ct);
	Task<List<ValueDto>> GetLastValuesAsync(string fileName, int count = 10);
}

public sealed class CsvUploadService : ICsvUploadService
{
	private static readonly DateTime MinAllowedDate = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
	private readonly AppDbContext _db;

	private static readonly string[] AllowedDateFormats =
	{
		"yyyy-MM-dd'T'HH:mm:ss'Z'",
		"yyyy-MM-dd'T'HH:mm:ss.FFF'Z'",
		"yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'"
	};

	public CsvUploadService(AppDbContext db)
	{
		_db = db;
	}

	public async Task UploadAsync(IFormFile file, CancellationToken ct)
	{
		if (file == null || file.Length == 0)
			throw new InvalidOperationException("Файл не передан или пуст");

		var fileName = file.FileName;
		var rows = ParseAndValidate(file);

		await using var transaction = await _db.Database.BeginTransactionAsync(ct);

		try
		{
			await _db.Values.Where(x => x.FileName == fileName).ExecuteDeleteAsync(ct);
			await _db.Results.Where(x => x.FileName == fileName).ExecuteDeleteAsync(ct);

			var valueEntities = rows.Select(r => new ValueEntity
			{
				FileName = fileName,
				Date = r.Date,
				ExecutionTime = r.ExecutionTime,
				Value = r.Value
			}).ToList();

			await _db.Values.AddRangeAsync(valueEntities, ct);
			await _db.SaveChangesAsync(ct);

			var resultEntity = CalculateResult(fileName, rows);
			await _db.Results.AddAsync(resultEntity, ct);
			await _db.SaveChangesAsync(ct);

			await transaction.CommitAsync(ct);
		}
		catch
		{
			await transaction.RollbackAsync(ct);
			throw;
		}
	}

	private static List<CsvRow> ParseAndValidate(IFormFile file)
	{
		var rows = new List<CsvRow>();
		using var stream = file.OpenReadStream();
		using var reader = new StreamReader(stream);

		string? line;
		var lineNumber = 0;

		while ((line = reader.ReadLine()) != null)
		{
			lineNumber++;
			if (lineNumber == 1)
			{
				if (!line.Equals("Date;ExecutionTime;Value", StringComparison.OrdinalIgnoreCase))
					throw new InvalidOperationException("Некорректный заголовок CSV");
				continue;
			}

			var parts = line.Split(';');
			if (parts.Length != 3)
				throw new InvalidOperationException($"Неверный формат строки {lineNumber}");

			if (!DateTime.TryParseExact(parts[0], AllowedDateFormats, CultureInfo.InvariantCulture,
					DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date))
				throw new InvalidOperationException($"Некорректная дата в строке {lineNumber}");

			if (date.Kind != DateTimeKind.Utc)
				date = DateTime.SpecifyKind(date, DateTimeKind.Utc);

			if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var executionTime))
				throw new InvalidOperationException($"Некорректное время выполнения в строке {lineNumber}");

			if (!double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
				throw new InvalidOperationException($"Некорректное значение показателя в строке {lineNumber}");

			if (date < MinAllowedDate || date > DateTime.UtcNow)
				throw new InvalidOperationException($"Дата вне допустимого диапазона в строке {lineNumber}");

			if (executionTime < 0)
				throw new InvalidOperationException($"ExecutionTime < 0 в строке {lineNumber}");

			if (value < 0)
				throw new InvalidOperationException($"Value < 0 в строке {lineNumber}");

			rows.Add(new CsvRow(date, executionTime, value));
		}

		if (rows.Count < 1 || rows.Count > 10_000)
			throw new InvalidOperationException("Количество строк должно быть от 1 до 10 000");

		return rows;
	}

	private static ResultEntity CalculateResult(string fileName, List<CsvRow> rows)
	{
		var orderedByDate = rows.OrderBy(r => r.Date).ToList();
		var orderedByValue = rows.OrderBy(r => r.Value).ToList();

		var minDate = orderedByDate.First().Date;
		var maxDate = orderedByDate.Last().Date;

		var median = orderedByValue.Count % 2 == 0
			? (orderedByValue[orderedByValue.Count / 2 - 1].Value +
			   orderedByValue[orderedByValue.Count / 2].Value) / 2
			: orderedByValue[orderedByValue.Count / 2].Value;

		return new ResultEntity
		{
			FileName = fileName,
			StartDate = minDate,
			DateDeltaSeconds = (maxDate - minDate).TotalSeconds,
			AvgExecutionTime = rows.Average(x => x.ExecutionTime),
			AvgValue = rows.Average(x => x.Value),
			MedianValue = median,
			MinValue = rows.Min(x => x.Value),
			MaxValue = rows.Max(x => x.Value)
		};
	}

	private sealed record CsvRow(DateTime Date, double ExecutionTime, double Value);

	public async Task<List<ValueDto>> GetLastValuesAsync(string fileName, int count = 10)
	{
		if (string.IsNullOrWhiteSpace(fileName))
			throw new InvalidOperationException("Имя файла не может быть пустым");

		var values = await _db.Values
			.Where(x => x.FileName == fileName)
			.OrderByDescending(x => x.Date)
			.Take(count)
			.Select(x => new ValueDto
			{
				Date = x.Date,
				ExecutionTime = x.ExecutionTime,
				Value = x.Value
			})
			.ToListAsync();

		return values;
	}
}
