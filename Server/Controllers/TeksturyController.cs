
using Microsoft.AspNetCore.Mvc;

namespace GEORGE.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TeksturyController : ControllerBase
    {
        private readonly IWebHostEnvironment _environment;

        public TeksturyController(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        [HttpGet]
        public IActionResult GetTekstury()
        {
            string folder = Path.Combine(
                _environment.WebRootPath,
                "tekstury"
            );

            if (!Directory.Exists(folder))
                return Ok(new List<string>());

            var pliki = Directory.GetFiles(folder)
                .Where(x =>
                    new[] { ".jpg", ".jpeg", ".png", ".webp" }
                    .Contains(Path.GetExtension(x).ToLowerInvariant()))
                .Select(x => Path.GetFileName(x))
                .OrderBy(x => x)
                .ToList();

            return Ok(pliki);
        }
    }
}
