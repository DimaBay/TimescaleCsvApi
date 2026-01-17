using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimescaleCsvApi.Dtos;
using TimescaleCsvApi.Infrastructure;

namespace TimescaleCsvApi.Controllers;

[ApiController]
[Route("api/results")]
public sealed class ResultsController : ControllerBase
{
	private readonly AppDbContext _db;

	public ResultsController(AppDbContext db)
	{
		_db = db;
	}

	[HttpGet]
	public async Task<IActionResult> GetResults([FromQuery] ResultsFilterDto filter)
	{
		var query = _db.Results.AsQueryable();

		if (!string.IsNullOrWhiteSpace(filter.FileName))
			query = query.Where(x => x.FileName == filter.FileName);

		if (filter.StartDateFrom.HasValue)
			query = query.Where(x => x.StartDate >= filter.StartDateFrom.Value);

		if (filter.StartDateTo.HasValue)
			query = query.Where(x => x.StartDate <= filter.StartDateTo.Value);

		if (filter.AvgValueFrom.HasValue)
			query = query.Where(x => x.AvgValue >= filter.AvgValueFrom.Value);

		if (filter.AvgValueTo.HasValue)
			query = query.Where(x => x.AvgValue <= filter.AvgValueTo.Value);

		if (filter.AvgExecutionTimeFrom.HasValue)
			query = query.Where(x => x.AvgExecutionTime >= filter.AvgExecutionTimeFrom.Value);

		if (filter.AvgExecutionTimeTo.HasValue)
			query = query.Where(x => x.AvgExecutionTime <= filter.AvgExecutionTimeTo.Value);

		var results = await query
			.Select(x => new ResultDto
			{
				FileName = x.FileName,
				StartDate = x.StartDate,
				DateDeltaSeconds = x.DateDeltaSeconds,
				AvgExecutionTime = x.AvgExecutionTime,
				AvgValue = x.AvgValue,
				MedianValue = x.MedianValue,
				MinValue = x.MinValue,
				MaxValue = x.MaxValue
			})
			.ToListAsync();

		return Ok(results);
	}
}
