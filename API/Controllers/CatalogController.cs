using Microsoft.AspNetCore.Mvc;
using DAL;
using Model;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CatalogController : ControllerBase
    {
        private readonly CatalogDB _catalogDb;

        public CatalogController(CatalogDB catalogDb)
        {
            _catalogDb = catalogDb;
        }

        // GET: api/catalog/bands
        [HttpGet("bands")]
        public async Task<IActionResult> GetBands()
        {
            var bands = await _catalogDb.GetAllBandsAsync();
            return Ok(bands);
        }

        // POST: api/catalog/bands
        // הפעולה החדשה שמקבלת את הלהקה (כולל התמונה) מהקליינט ושומרת ב-DB
        [HttpPost("bands")]
        public async Task<IActionResult> AddBand([FromBody] Band newBand)
        {
            if (newBand == null || string.IsNullOrWhiteSpace(newBand.Name))
            {
                return BadRequest("Band data is missing or invalid.");
            }

            bool isAdded = await _catalogDb.AddBandAsync(newBand);

            if (isAdded)
            {
                return Ok(new { message = "Band added successfully!" });
            }
            else
            {
                return StatusCode(500, "Failed to add the band to the database.");
            }
        }

        // GET: api/catalog/songs
        [HttpGet("songs")]
        public async Task<IActionResult> GetSongs()
        {
            var songs = await _catalogDb.GetAllSongsAsync();
            return Ok(songs);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllBands([FromQuery] string search = "", [FromQuery] string genre = "")
        {
            // מעביר את פרמטרי החיפוש ישירות ל-DAL
            var bands = await _catalogDb.GetBandsAsync(search, genre);
            return Ok(bands);
        }

        [HttpGet("genres")]
        public async Task<IActionResult> GetGenres()
        {
            var genres = await _catalogDb.GetGenresAsync();
            return Ok(genres);
        }
    }

}