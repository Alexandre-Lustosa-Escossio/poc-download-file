using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DownloadController : ControllerBase
{
    private readonly CacheService _cacheService;

    public DownloadController(CacheService cacheService)
    {
        _cacheService = cacheService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Download(string fileId)
    {
        var url = await _cacheService.GetDownloadUrlAsync(fileId);
        return Ok(new { url });
    }
}