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

    [HttpGet("download")]
    public async Task<IActionResult> Download(string fileId)
    {
        var fileStream = await _cacheService.GetOrDownloadFileAsync(fileId);
        return File(fileStream, "application/pdf", "downloaded.pdf");
    }
}