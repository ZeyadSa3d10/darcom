using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [EnableRateLimiting("api-read")]
    public IActionResult Get() => Ok(new { success = true, message = "Darcom API is running." });
}
