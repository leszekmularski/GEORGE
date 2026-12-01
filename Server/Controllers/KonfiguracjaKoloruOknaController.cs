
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

        private const int MaxTextureBytes = 20_000_000;

        public KonfiguracjaKolorowOkienController(
            ApplicationDbContext context,
            IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // =========================================================
        // GET: KOLORY TYLKO DLA JEDNEGO SYSTEMU
        // GET api/konfiguracja-kolorow-okien?systemId={guid}
        // =========================================================

        [HttpGet]
        public async Task<ActionResult<List<KonfiguracjaKoloruOkna>>> GetAll(
            [FromQuery] Guid systemId)
        {
            if (systemId == Guid.Empty)
                return BadRequest("IdSystemu jest wymagane.");

            var list = await _context.KonfiguracjeKolorowOkien
                .AsNoTracking()
                .Where(k => k.IdSystemu == systemId)
                .OrderBy(k => k.NazwaKoloru)
                .ToListAsync();

            return Ok(list);
        }

        // =========================================================
        // GET: PO RowId I IdSystemu
        // GET api/konfiguracja-kolorow-okien/by-row/{rowId}?systemId={guid}
        // =========================================================

        [HttpGet("by-row/{rowId:guid}")]
        public async Task<ActionResult<KonfiguracjaKoloruOkna>> GetByRowId(
            Guid rowId,
            [FromQuery] Guid systemId)
        {
            if (rowId == Guid.Empty || systemId == Guid.Empty)
                return BadRequest("RowId i IdSystemu są wymagane.");

            var entity = await _context.KonfiguracjeKolorowOkien
                .AsNoTracking()
                .FirstOrDefaultAsync(k =>
                    k.RowId == rowId &&
                    k.IdSystemu == systemId);

            return entity == null ? NotFound() : Ok(entity);
        }

        // =========================================================
        // UPSERT PO RowId
        // PUT api/konfiguracja-kolorow-okien/by-row/{rowId}?systemId={guid}
        // =========================================================

        [HttpPut("by-row/{rowId:guid}")]
        public async Task<ActionResult<KonfiguracjaKoloruOkna>> UpsertByRowId(
            Guid rowId,
            [FromQuery] Guid systemId,
            [FromBody] KonfiguracjaKoloruOkna dto)
        {
            if (dto == null)
                return BadRequest("Brak danych konfiguracji.");

            if (rowId == Guid.Empty || systemId == Guid.Empty)
                return BadRequest("RowId i IdSystemu są wymagane.");

            if (dto.RowId != Guid.Empty && dto.RowId != rowId)
                return BadRequest("RowId w adresie i obiekcie są różne.");

            if (dto.IdSystemu != Guid.Empty && dto.IdSystemu != systemId)
                return BadRequest("Konfiguracja należy do innego systemu.");

            var entity = await _context.KonfiguracjeKolorowOkien
                .FirstOrDefaultAsync(k => k.RowId == rowId);

            if (entity == null)
            {
                entity = new KonfiguracjaKoloruOkna
                {
                    Id = Guid.NewGuid(),
                    RowId = rowId,
                    IdSystemu = systemId,
                    NazwaKoloru = NormalizeNazwa(dto.NazwaKoloru),
                    Uwagi = NormalizeUwagi(dto.Uwagi),
                    TeksturaPath = NormalizeTeksturaPath(dto.TeksturaPath),
                    DataUtworzenia = DateTime.UtcNow,
                    DataModyfikacji = null
                };

                _context.KonfiguracjeKolorowOkien.Add(entity);
            }
            else
            {
                // Najważniejsza kontrola:
                // istniejący RowId nie może zostać przeniesiony
                // do innego systemu.
                if (entity.IdSystemu != systemId)
                {
                    return Conflict(
                        "Ten kolor należy do innego systemu okiennego.");
                }

                entity.NazwaKoloru = NormalizeNazwa(dto.NazwaKoloru);
                entity.Uwagi = NormalizeUwagi(dto.Uwagi);
                entity.TeksturaPath = NormalizeTeksturaPath(dto.TeksturaPath);
                entity.DataModyfikacji = DateTime.UtcNow;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                return Conflict(
                    $"Nie udało się zapisać konfiguracji: {ex.InnerException?.Message ?? ex.Message}");
            }

            return Ok(entity);
        }

        // =========================================================
        // DELETE PO RowId I IdSystemu
        // DELETE api/konfiguracja-kolorow-okien/by-row/{rowId}?systemId={guid}
        // =========================================================

        [HttpDelete("by-row/{rowId:guid}")]
        public async Task<IActionResult> DeleteByRowId(
            Guid rowId,
            [FromQuery] Guid systemId)
        {
            if (rowId == Guid.Empty || systemId == Guid.Empty)
                return BadRequest("RowId i IdSystemu są wymagane.");

            var entity = await _context.KonfiguracjeKolorowOkien
                .FirstOrDefaultAsync(k =>
                    k.RowId == rowId &&
                    k.IdSystemu == systemId);

            if (entity == null)
                return NotFound();

            var oldPath = entity.TeksturaPath;

            _context.KonfiguracjeKolorowOkien.Remove(entity);
            await _context.SaveChangesAsync();

            await DeleteTextureFileIfUnusedAsync(oldPath);

            return NoContent();
        }

        // =========================================================
        // UPLOAD TEKSTURY
        // POST api/konfiguracja-kolorow-okien/upload-texture/{rowId}?systemId={guid}
        // =========================================================

        [HttpPost("upload-texture/{rowId:guid}")]
        [RequestSizeLimit(28_000_000)]
        [Produces("application/json")]
        public async Task<ActionResult<TextureResponseDto>> UploadTexture(
            Guid rowId,
            [FromQuery] Guid systemId,
            [FromBody] TextureUploadDto dto)
        {
            if (rowId == Guid.Empty || systemId == Guid.Empty)
                return BadRequest("RowId i IdSystemu są wymagane.");

            if (dto == null || string.IsNullOrWhiteSpace(dto.Base64))
                return BadRequest("Brak danych obrazu.");

            byte[] bytes;

            try
            {
                bytes = Convert.FromBase64String(dto.Base64);
            }
            catch (FormatException)
            {
                return BadRequest("Nieprawidłowy format Base64.");
            }

            if (bytes.Length == 0)
                return BadRequest("Plik tekstury jest pusty.");

            if (bytes.Length > MaxTextureBytes)
                return BadRequest("Tekstura przekracza limit 20 MB.");

            // Najpierw sprawdzamy rekord.
            // Nie zapisujemy plików dla nieistniejących kolorów.
            var entity = await _context.KonfiguracjeKolorowOkien
                .FirstOrDefaultAsync(k =>
                    k.RowId == rowId &&
                    k.IdSystemu == systemId);

            if (entity == null)
                return NotFound("Nie znaleziono koloru w podanym systemie.");

            var folder = GetTextureFolder();

            Directory.CreateDirectory(folder);

            var fileName = $"{rowId}_{Guid.NewGuid():N}.jpg";
            var fullPath = Path.Combine(folder, fileName);
            var relativePath = $"/tekstury/{fileName}";

            var oldPath = entity.TeksturaPath;

            try
            {
                await System.IO.File.WriteAllBytesAsync(fullPath, bytes);

                entity.TeksturaPath = relativePath;
                entity.DataModyfikacji = DateTime.UtcNow;

                await _context.SaveChangesAsync();
            }
            catch
            {
                // Jeżeli zapis do bazy się nie powiedzie,
                // usuwamy nowo utworzony plik.
                try
                {
                    if (System.IO.File.Exists(fullPath))
                        System.IO.File.Delete(fullPath);
                }
                catch
                {
                    // Nie nadpisujemy pierwotnego wyjątku.
                }

                throw;
            }

            // Stary plik usuwamy dopiero po udanym zapisie do bazy.
            await DeleteTextureFileIfUnusedAsync(oldPath);

            return Ok(new TextureResponseDto
            {
                Path = relativePath
            });
        }

        // =========================================================
        // IMPORT DLA JEDNEGO SYSTEMU
        // POST api/konfiguracja-kolorow-okien/IMPORT
        // ?systemId={guid}&replaceAll=true/false
        // =========================================================

        [HttpPost("IMPORT")]
        public async Task<IActionResult> Import(
            [FromQuery] Guid systemId,
            [FromQuery] bool replaceAll,
            [FromBody] List<KonfiguracjaKoloruOkna> items)
        {
            if (systemId == Guid.Empty)
                return BadRequest("IdSystemu jest wymagane.");

            if (items == null || items.Count == 0)
                return BadRequest("Brak danych do importu.");

            // Walidacja wszystkich danych przed zmianą bazy.
            foreach (var dto in items)
            {
                if (dto.IdSystemu != Guid.Empty &&
                    dto.IdSystemu != systemId)
                {
                    return BadRequest(
                        $"Kolor '{dto.NazwaKoloru}' należy do innego systemu.");
                }

                if (dto.RowId == Guid.Empty)
                    dto.RowId = Guid.NewGuid();

                dto.IdSystemu = systemId;
            }

            var duplicate = items
                .GroupBy(x => x.RowId)
                .FirstOrDefault(g => g.Count() > 1);

            if (duplicate != null)
                return BadRequest($"Powielony RowId: {duplicate.Key}");

            var rowIds = items.Select(x => x.RowId).ToList();

            // RowId nie może należeć do innego systemu.
            var conflicting = await _context.KonfiguracjeKolorowOkien
                .AsNoTracking()
                .AnyAsync(k =>
                    rowIds.Contains(k.RowId) &&
                    k.IdSystemu != systemId);

            if (conflicting)
            {
                return Conflict(
                    "Import zawiera RowId przypisany do innego systemu.");
            }

            var oldPaths = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var existing = await _context.KonfiguracjeKolorowOkien
                    .Where(k => k.IdSystemu == systemId)
                    .ToListAsync();

                var incomingIds = items
                    .Select(x => x.RowId)
                    .ToHashSet();

                // replaceAll oznacza zastąpienie danych
                // tylko w aktualnym systemie.
                if (replaceAll)
                {
                    var toRemove = existing
                        .Where(x => !incomingIds.Contains(x.RowId))
                        .ToList();

                    foreach (var entity in toRemove)
                    {
                        if (!string.IsNullOrWhiteSpace(entity.TeksturaPath))
                            oldPaths.Add(entity.TeksturaPath);

                        _context.KonfiguracjeKolorowOkien.Remove(entity);
                    }
                }

                foreach (var dto in items)
                {
                    var entity = existing.FirstOrDefault(x =>
                        x.RowId == dto.RowId);

                    var newTexturePath =
                        NormalizeTeksturaPath(dto.TeksturaPath);

                    if (entity == null)
                    {
                        entity = new KonfiguracjaKoloruOkna
                        {
                            Id = Guid.NewGuid(),
                            RowId = dto.RowId,
                            IdSystemu = systemId,
                            NazwaKoloru = NormalizeNazwa(dto.NazwaKoloru),
                            Uwagi = NormalizeUwagi(dto.Uwagi),
                            TeksturaPath = newTexturePath,
                            DataUtworzenia = DateTime.UtcNow,
                            DataModyfikacji = null
                        };

                        _context.KonfiguracjeKolorowOkien.Add(entity);
                    }
                    else
                    {
                        if (!string.Equals(
                            entity.TeksturaPath,
                            newTexturePath,
                            StringComparison.OrdinalIgnoreCase) &&
                            !string.IsNullOrWhiteSpace(entity.TeksturaPath))
                        {
                            oldPaths.Add(entity.TeksturaPath);
                        }

                        entity.NazwaKoloru = NormalizeNazwa(dto.NazwaKoloru);
                        entity.Uwagi = NormalizeUwagi(dto.Uwagi);
                        entity.TeksturaPath = newTexturePath;
                        entity.DataModyfikacji = DateTime.UtcNow;
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            // Pliki usuwamy dopiero po udanym zapisie.
            foreach (var path in oldPaths)
                await DeleteTextureFileIfUnusedAsync(path);

            return Ok(new
            {
                message = "Zaimportowano konfiguracje systemu.",
                systemId,
                count = items.Count,
                replaceAll
            });
        }

        // =========================================================
        // RESET TYLKO JEDNEGO SYSTEMU
        // POST api/konfiguracja-kolorow-okien/RESET?systemId={guid}
        // =========================================================

        [HttpPost("RESET")]
        public async Task<IActionResult> Reset(
            [FromQuery] Guid systemId)
        {
            if (systemId == Guid.Empty)
                return BadRequest("IdSystemu jest wymagane.");

            var entities = await _context.KonfiguracjeKolorowOkien
                .Where(k => k.IdSystemu == systemId)
                .ToListAsync();

            var paths = entities
                .Where(k => !string.IsNullOrWhiteSpace(k.TeksturaPath))
                .Select(k => k.TeksturaPath!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            _context.KonfiguracjeKolorowOkien.RemoveRange(entities);

            await _context.SaveChangesAsync();

            foreach (var path in paths)
                await DeleteTextureFileIfUnusedAsync(path);

            return Ok(new
            {
                message = "Kolory wskazanego systemu zostały wyczyszczone.",
                systemId,
                count = entities.Count
            });
        }

        // =========================================================
        // NORMALIZACJA DANYCH
        // =========================================================

        private static string NormalizeNazwa(string? nazwa)
        {
            if (string.IsNullOrWhiteSpace(nazwa))
                return "Nowy kolor";

            nazwa = nazwa.Trim();

            return nazwa.Length > 100
                ? nazwa[..100]
                : nazwa;
        }

        private static string? NormalizeUwagi(string? uwagi)
        {
            if (string.IsNullOrWhiteSpace(uwagi))
                return null;

            uwagi = uwagi.Trim();

            return uwagi.Length > 2000
                ? uwagi[..2000]
                : uwagi;
        }
        private static string? NormalizeTeksturaPath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            path = path.Trim().Replace('\\', '/');

            if (!path.StartsWith(
                "/tekstury/",
                StringComparison.OrdinalIgnoreCase))
                return null;

            if (path.Contains("..") ||
                path.Contains(':') ||
                path.Contains('?') ||
                path.Contains('#'))
                return null;

            var fileName = path["/tekstury/".Length..];

            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName.Contains('/'))
                return null;

            return path;
        }

        // =========================================================
        // KATALOG TEKSTUR
        // =========================================================

        private string GetTextureFolder()
        {
            var webRoot = _env.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRoot))
                webRoot = Path.Combine(_env.ContentRootPath, "wwwroot");

            return Path.Combine(webRoot, "tekstury");
        }

        // =========================================================
        // BEZPIECZNE USUWANIE PLIKU
        // Usuwamy tylko pliki z /wwwroot/tekstury/
        // i tylko wtedy, gdy nie korzysta z nich inny rekord.
        // =========================================================

        private async Task DeleteTextureFileIfUnusedAsync(string? relPath)
        {
            if (string.IsNullOrWhiteSpace(relPath))
                return;

            string normalized;

            try
            {
                normalized = NormalizeTeksturaPath(relPath)!;
            }
            catch
            {
                return;
            }

            var stillUsed = await _context.KonfiguracjeKolorowOkien
                .AsNoTracking()
                .AnyAsync(k => k.TeksturaPath == normalized);

            if (stillUsed)
                return;

            try
            {
                var folder = GetTextureFolder();
                var root = Path.GetFullPath(folder);

                var fileName = normalized["/tekstury/".Length..];

                // Nie dopuszczamy podkatalogów ani traversal.
                if (string.IsNullOrWhiteSpace(fileName) ||
                    fileName.Contains('/') ||
                    fileName.Contains('\\') ||
                    fileName.Contains(".."))
                {
                    return;
                }

                var physicalPath = Path.GetFullPath(
                    Path.Combine(root, fileName));

                var rootWithSeparator =
                    root.TrimEnd(
                        Path.DirectorySeparatorChar,
                        Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;

                if (!physicalPath.StartsWith(
                    rootWithSeparator,
                    OperatingSystem.IsWindows()
                        ? StringComparison.OrdinalIgnoreCase
                        : StringComparison.Ordinal))
                {
                    return;
                }

                if (System.IO.File.Exists(physicalPath))
                    System.IO.File.Delete(physicalPath);
            }
            catch
            {
                // Błąd usuwania pliku nie powinien cofać
                // poprawnie zapisanej operacji na bazie.
            }
        }
    }
}
