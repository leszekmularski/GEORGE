using GEORGE.Server.DTOs;
using GEORGE.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GEORGE.Server.Controllers
{
    [ApiController]
    [Route("api/konfiguracja-kolorow-okien")]
    public class KonfiguracjaKolorowOkienController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public KonfiguracjaKolorowOkienController(
            ApplicationDbContext context,
            IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET api/konfiguracja-kolorow-okien?systemId={guid}
        [HttpGet]
        public async Task<ActionResult<List<KonfiguracjaKoloruOkna>>> GetAll(
            [FromQuery] Guid? systemId = null)
        {
            var query = _context.KonfiguracjeKolorowOkien.AsQueryable();

            if (systemId.HasValue && systemId.Value != Guid.Empty)
                query = query.Where(k => k.IdSystemu == systemId.Value);

            var list = await query
                .OrderBy(k => k.NazwaKoloru)
                .AsNoTracking()
                .ToListAsync();

            return Ok(list);
        }

        // GET api/konfiguracja-kolorow-okien/{id}
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<KonfiguracjaKoloruOkna>> GetById(Guid id)
        {
            var entity = await _context.KonfiguracjeKolorowOkien
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Id == id);

            return entity == null ? NotFound() : Ok(entity);
        }

        // GET api/konfiguracja-kolorow-okien/by-row/{rowId}
        [HttpGet("by-row/{rowId:guid}")]
        public async Task<ActionResult<KonfiguracjaKoloruOkna>> GetByRowId(Guid rowId)
        {
            var entity = await _context.KonfiguracjeKolorowOkien
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.RowId == rowId);

            return entity == null ? NotFound() : Ok(entity);
        }

        // POST api/konfiguracja-kolorow-okien
        [HttpPost]
        public async Task<ActionResult<KonfiguracjaKoloruOkna>> Create(
            [FromBody] KonfiguracjaKoloruOkna dto)
        {
            if (dto == null) return BadRequest();

            if (dto.RowId == Guid.Empty)
                return BadRequest("RowId jest wymagane.");

            if (dto.IdSystemu == Guid.Empty)
                return BadRequest("IdSystemu jest wymagane.");

            if (await _context.KonfiguracjeKolorowOkien.AnyAsync(k => k.RowId == dto.RowId))
                return Conflict($"Konfiguracja dla RowId = {dto.RowId} już istnieje.");

            var entity = new KonfiguracjaKoloruOkna
            {
                Id = dto.Id == Guid.Empty ? Guid.NewGuid() : dto.Id,
                RowId = dto.RowId,
                IdSystemu = dto.IdSystemu,
                NazwaKoloru = NormalizeNazwa(dto.NazwaKoloru),
                Uwagi = dto.Uwagi?.Trim(),
                TeksturaPath = NormalizeTeksturaPath(dto.TeksturaPath),
                DataUtworzenia = DateTime.UtcNow,
                DataModyfikacji = null
            };

            _context.KonfiguracjeKolorowOkien.Add(entity);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
        }

        // PUT api/konfiguracja-kolorow-okien/{id}
        [HttpPut("{id:guid}")]
        public async Task<ActionResult<KonfiguracjaKoloruOkna>> Update(
            Guid id, [FromBody] KonfiguracjaKoloruOkna dto)
        {
            if (dto == null) return BadRequest();

            var entity = await _context.KonfiguracjeKolorowOkien
                .FirstOrDefaultAsync(k => k.Id == id);

            if (entity == null) return NotFound();

            entity.IdSystemu = dto.IdSystemu;
            entity.NazwaKoloru = NormalizeNazwa(dto.NazwaKoloru);
            entity.Uwagi = dto.Uwagi?.Trim();
            entity.TeksturaPath = NormalizeTeksturaPath(dto.TeksturaPath);
            entity.DataModyfikacji = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                return StatusCode(409, $"Konflikt współbieżności: {ex.Message}");
            }
            catch (DbUpdateException ex)
            {
                return StatusCode(500, ex.InnerException?.Message ?? ex.Message);
            }

            return Ok(entity);
        }

        // PUT api/konfiguracja-kolorow-okien/by-row/{rowId}  →  UPSERT
        // (strona zawsze operuje na RowId z trasy – nie zna Id rekordu)
        [HttpPut("by-row/{rowId:guid}")]
        public async Task<ActionResult<KonfiguracjaKoloruOkna>> UpsertByRowId(
            Guid rowId, [FromBody] KonfiguracjaKoloruOkna dto)
        {
            if (dto == null) return BadRequest();

            if (dto.IdSystemu == Guid.Empty)
                return BadRequest("IdSystemu jest wymagane.");

            var entity = await _context.KonfiguracjeKolorowOkien
                .FirstOrDefaultAsync(k => k.RowId == rowId);

            if (entity == null)
            {
                entity = new KonfiguracjaKoloruOkna
                {
                    Id = dto.Id == Guid.Empty ? Guid.NewGuid() : dto.Id,
                    RowId = rowId,
                    IdSystemu = dto.IdSystemu,
                    NazwaKoloru = NormalizeNazwa(dto.NazwaKoloru),
                    Uwagi = dto.Uwagi?.Trim(),
                    TeksturaPath = NormalizeTeksturaPath(dto.TeksturaPath),
                    DataUtworzenia = DateTime.UtcNow
                };
                _context.KonfiguracjeKolorowOkien.Add(entity);
            }
            else
            {
                entity.IdSystemu = dto.IdSystemu;
                entity.NazwaKoloru = NormalizeNazwa(dto.NazwaKoloru);
                entity.Uwagi = dto.Uwagi?.Trim();
                entity.TeksturaPath = NormalizeTeksturaPath(dto.TeksturaPath);
                entity.DataModyfikacji = DateTime.UtcNow;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                return StatusCode(500, ex.InnerException?.Message ?? ex.Message);
            }

            return Ok(entity);
        }

        // DELETE api/konfiguracja-kolorow-okien/{id}
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var entity = await _context.KonfiguracjeKolorowOkien
                .FirstOrDefaultAsync(k => k.Id == id);

            if (entity == null) return NotFound();

            await DeleteTextureFile(entity.TeksturaPath);
            _context.KonfiguracjeKolorowOkien.Remove(entity);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE api/konfiguracja-kolorow-okien/by-row/{rowId}
        [HttpDelete("by-row/{rowId:guid}")]
        public async Task<IActionResult> DeleteByRowId(Guid rowId)
        {
            var entity = await _context.KonfiguracjeKolorowOkien
                .FirstOrDefaultAsync(k => k.RowId == rowId);

            if (entity == null) return NotFound();

            await DeleteTextureFile(entity.TeksturaPath);
            _context.KonfiguracjeKolorowOkien.Remove(entity);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST api/konfiguracja-kolorow-okien/upload-texture/{rowId}
        // POST api/konfiguracja-kolorow-okien/upload-texture/{rowId}
        [HttpPost("upload-texture/{rowId:guid}")]
        [RequestSizeLimit(20_000_000)] // 20 MB
        [Produces("application/json")]   // ⭐ wymusza JSON
        public async Task<ActionResult<TextureResponseDto>> UploadTexture(
            Guid rowId, [FromBody] TextureUploadDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Base64))
                return BadRequest("Brak danych obrazu.");

            byte[] bytes;
            try { bytes = Convert.FromBase64String(dto.Base64); }
            catch (FormatException) { return BadRequest("Nieprawidłowy base64."); }

            if (bytes.Length == 0) return BadRequest("Pusty obraz.");

            var folder = Path.Combine(_env.WebRootPath, "tekstury");
            Directory.CreateDirectory(folder);

            var fileName = $"{rowId}_{DateTime.UtcNow:yyyyMMddHHmmssfff}.jpg";
            var fullPath = Path.Combine(folder, fileName);
            await System.IO.File.WriteAllBytesAsync(fullPath, bytes);

            var relPath = $"/tekstury/{fileName}";

            var existing = await _context.KonfiguracjeKolorowOkien
                .FirstOrDefaultAsync(k => k.RowId == rowId);

            if (existing != null)
            {
                await DeleteTextureFile(existing.TeksturaPath);
                existing.TeksturaPath = relPath;
                existing.DataModyfikacji = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            // ⭐ Zwracamy OBIEKT – zawsze serializowany jako JSON
            return Ok(new TextureResponseDto { Path = relPath });
        }

        // POST api/konfiguracja-kolorow-okien/IMPORT?replaceAll=true
        [HttpPost("IMPORT")]
        public async Task<IActionResult> Import(
            [FromBody] List<KonfiguracjaKoloruOkna> items,
            [FromQuery] bool replaceAll = true)
        {
            if (items == null) return BadRequest("Brak danych.");

            if (replaceAll)
            {
                var existing = await _context.KonfiguracjeKolorowOkien
                    .Where(k => k.TeksturaPath != null)
                    .Select(k => k.TeksturaPath!)
                    .ToListAsync();

                foreach (var p in existing)
                    await DeleteTextureFile(p);

                await _context.KonfiguracjeKolorowOkien.ExecuteDeleteAsync();
            }

            foreach (var dto in items)
            {
                if (dto.RowId == Guid.Empty) dto.RowId = Guid.NewGuid();
                if (dto.IdSystemu == Guid.Empty) dto.IdSystemu = Guid.NewGuid();

                _context.KonfiguracjeKolorowOkien.Add(new KonfiguracjaKoloruOkna
                {
                    Id = dto.Id == Guid.Empty ? Guid.NewGuid() : dto.Id,
                    RowId = dto.RowId,
                    IdSystemu = dto.IdSystemu,
                    NazwaKoloru = NormalizeNazwa(dto.NazwaKoloru),
                    Uwagi = dto.Uwagi?.Trim(),
                    TeksturaPath = NormalizeTeksturaPath(dto.TeksturaPath),
                    DataUtworzenia = DateTime.UtcNow,
                    DataModyfikacji = null
                });
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Zaimportowano konfiguracje.", count = items.Count });
        }

        // POST api/konfiguracja-kolorow-okien/RESET
        [HttpPost("RESET")]
        public async Task<IActionResult> Reset()
        {
            var paths = await _context.KonfiguracjeKolorowOkien
                .Where(k => k.TeksturaPath != null)
                .Select(k => k.TeksturaPath!)
                .ToListAsync();

            foreach (var p in paths)
                await DeleteTextureFile(p);

            await _context.KonfiguracjeKolorowOkien.ExecuteDeleteAsync();

            return Ok(new { message = "Konfiguracje kolorów wyczyszczone.", count = 0 });
        }

        // ═══════════════════════════════════════════════════════════
        // Helpery — defensywna walidacja (jak w PakietySzyboweController)
        // ═══════════════════════════════════════════════════════════

        private static string NormalizeNazwa(string? nazwa)
        {
            if (string.IsNullOrWhiteSpace(nazwa)) return "Nowy kolor";
            nazwa = nazwa.Trim();
            return nazwa.Length > 100 ? nazwa.Substring(0, 100) : nazwa;
        }

        private static string? NormalizeTeksturaPath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            path = path.Trim();
            if (path.Length > 500) return null;
            if (!path.StartsWith('/')) path = "/" + path;
            return path;
        }

        private async Task DeleteTextureFile(string? relPath)
        {
            if (string.IsNullOrWhiteSpace(relPath)) return;

            try
            {
                var physical = Path.Combine(_env.WebRootPath,
                    relPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

                if (System.IO.File.Exists(physical))
                    await Task.Run(() => System.IO.File.Delete(physical));
            }
            catch
            {
                // błąd usuwania pliku nie powinien blokować operacji na encji
            }
        }
    }
}