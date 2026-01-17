using Microsoft.AspNetCore.Mvc;
using TimescaleCsvApi.Services;
using TimescaleCsvApi.Dtos;

namespace TimescaleCsvApi.Controllers;

[ApiController]
[Route("api/values")]
public sealed class ValuesController : ControllerBase
{
	private readonly ICsvUploadService _service;

	public ValuesController(ICsvUploadService service)
	{
		_service = service;
	}

	[HttpGet("last")]
	public async Task<IActionResult> GetLastValues(
		[FromQuery] string fileName)
	{
		try
		{
			var values = await _service.GetLastValuesAsync(fileName, 10);
			return Ok(values);
		}
		catch (InvalidOperationException ex)
		{
			return BadRequest(new { error = ex.Message });
		}
	}
}
