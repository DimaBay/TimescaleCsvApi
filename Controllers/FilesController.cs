using Microsoft.AspNetCore.Mvc;
using TimescaleCsvApi.Services;

namespace TimescaleCsvApi.Controllers;

[ApiController]
[Route("api/files")]
public sealed class FilesController : ControllerBase
{
	private readonly ICsvUploadService _service;

	public FilesController(ICsvUploadService service)
	{
		_service = service;
	}

	[HttpPost("upload")]
	public async Task<IActionResult> Upload([FromForm] FileUploadDto dto, CancellationToken ct)
	{
		if (dto.File == null || dto.File.Length == 0)
			return BadRequest("Файл не выбран.");

		try
		{
			await _service.UploadAsync(dto.File, ct);
			return Ok(new { message = "Файл успешно загружен" });
		}
		catch (InvalidOperationException ex)
		{
			return BadRequest(new { error = ex.Message });
		}
	}


}
