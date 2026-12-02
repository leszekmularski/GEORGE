using GEORGE.Shared.Models;
using GEORGE.Shared.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GEORGE.Server.Controllers;

[ApiController]
[Route("api/okucia")]
public class OkuciaController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _environment;

    public OkuciaController(ApplicationDbContext db, IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    [HttpGet("producenci")]
    public async Task<ActionResult<List<OkuciaProducentDto>>> GetProducenci()
    {
        var result = await _db.OkuciaProducenci.AsNoTracking()
            .OrderBy(x => x.Nazwa)
            .Select(x => new OkuciaProducentDto
            {
                RowId = x.RowId, Nazwa = x.Nazwa, AdresWWW = x.AdresWWW, Aktywny = x.Aktywny
            }).ToListAsync();
        return Ok(result);
    }

    [HttpGet("systemy")]
    public async Task<ActionResult<List<OkuciaSystemDto>>> GetSystemy([FromQuery] Guid? rowIdProducenta)
    {
        var query = _db.OkuciaSystemy.AsNoTracking().Include(x => x.Producent).AsQueryable();
        if (rowIdProducenta.HasValue)
            query = query.Where(x => x.RowIdProducenta == rowIdProducenta.Value);

        var result = await query.OrderBy(x => x.Nazwa).Select(x => new OkuciaSystemDto
        {
            RowId = x.RowId, RowIdProducenta = x.RowIdProducenta, Nazwa = x.Nazwa,
            Opis = x.Opis, Aktywny = x.Aktywny, NazwaProducenta = x.Producent != null ? x.Producent.Nazwa : null
        }).ToListAsync();
        return Ok(result);
    }

    [HttpGet("kategorie")]
    public async Task<ActionResult<List<OkuciaKategoriaDto>>> GetKategorie()
    {
        var result = await _db.OkuciaKategorie.AsNoTracking()
            .OrderBy(x => x.Kolejnosc).ThenBy(x => x.Nazwa)
            .Select(x => new OkuciaKategoriaDto
            {
                RowId = x.RowId, Nazwa = x.Nazwa, Kolejnosc = x.Kolejnosc, Aktywna = x.Aktywna
            }).ToListAsync();
        return Ok(result);
    }

    [HttpGet("elementy")]
    public async Task<ActionResult<List<OkuciaElementDto>>> GetElementy(
        [FromQuery] Guid? rowIdSystemu, [FromQuery] Guid? rowIdKategorii, [FromQuery] string? fraza)
    {
        var query = _db.OkuciaElementy.AsNoTracking()
            .Include(x => x.System).Include(x => x.Kategoria).AsQueryable();

        if (rowIdSystemu.HasValue) query = query.Where(x => x.RowIdSystemu == rowIdSystemu.Value);
        if (rowIdKategorii.HasValue) query = query.Where(x => x.RowIdKategorii == rowIdKategorii.Value);
        if (!string.IsNullOrWhiteSpace(fraza))
        {
            var f = fraza.Trim();
            query = query.Where(x => x.Nazwa.Contains(f) ||
                (x.NumerKatalogowy != null && x.NumerKatalogowy.Contains(f)) ||
                (x.NumerSAP != null && x.NumerSAP.Contains(f)));
        }

        var result = await query.OrderBy(x => x.Nazwa).Select(x => new OkuciaElementDto
        {
            RowId = x.RowId, RowIdSystemu = x.RowIdSystemu, RowIdKategorii = x.RowIdKategorii,
            Nazwa = x.Nazwa, NumerKatalogowy = x.NumerKatalogowy, NumerSAP = x.NumerSAP,
            Opis = x.Opis, Szerokosc = x.Szerokosc, Wysokosc = x.Wysokosc, Grubosc = x.Grubosc,
            PunktBazowyX = x.PunktBazowyX, PunktBazowyY = x.PunktBazowyY,
            SciezkaSVG = x.SciezkaSVG, SciezkaDXF = x.SciezkaDXF, SciezkaPNG = x.SciezkaPNG,
            ZrodloDanych = x.ZrodloDanych, Aktywny = x.Aktywny, DataDodania = x.DataDodania,
            NazwaSystemu = x.System != null ? x.System.Nazwa : null,
            NazwaKategorii = x.Kategoria != null ? x.Kategoria.Nazwa : null
        }).ToListAsync();
        return Ok(result);
    }

    [HttpPost("elementy")]
    public async Task<ActionResult<OkuciaElementDto>> SaveElement([FromBody] OkuciaElementSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nazwa))
            return BadRequest("Nazwa elementu jest wymagana.");

        if (!await _db.OkuciaSystemy.AnyAsync(x => x.RowId == dto.RowIdSystemu))
            return BadRequest("Wybrany system okuć nie istnieje.");
        if (!await _db.OkuciaKategorie.AnyAsync(x => x.RowId == dto.RowIdKategorii))
            return BadRequest("Wybrana kategoria nie istnieje.");

        OkuciaElement entity;
        if (dto.RowId.HasValue)
        {
            entity = await _db.OkuciaElementy.FirstOrDefaultAsync(x => x.RowId == dto.RowId.Value);
            if (entity == null) return NotFound("Nie znaleziono elementu okuć.");
        }
        else
        {
            entity = new OkuciaElement { RowId = Guid.NewGuid(), DataDodania = DateTime.UtcNow };
            _db.OkuciaElementy.Add(entity);
        }

        entity.RowIdSystemu = dto.RowIdSystemu;
        entity.RowIdKategorii = dto.RowIdKategorii;
        entity.Nazwa = dto.Nazwa.Trim();
        entity.NumerKatalogowy = dto.NumerKatalogowy?.Trim();
        entity.NumerSAP = dto.NumerSAP?.Trim();
        entity.Opis = dto.Opis;
        entity.Szerokosc = dto.Szerokosc;
        entity.Wysokosc = dto.Wysokosc;
        entity.Grubosc = dto.Grubosc;
        entity.PunktBazowyX = dto.PunktBazowyX;
        entity.PunktBazowyY = dto.PunktBazowyY;
        entity.ZrodloDanych = dto.ZrodloDanych;
        entity.Aktywny = dto.Aktywny;

        await _db.SaveChangesAsync();
        return Ok(new { entity.RowId });
    }

    [HttpDelete("elementy/{rowId:guid}")]
    public async Task<IActionResult> DeleteElement(Guid rowId)
    {
        var entity = await _db.OkuciaElementy.FirstOrDefaultAsync(x => x.RowId == rowId);
        if (entity == null) return NotFound();
        _db.OkuciaElementy.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("elementy/{rowId:guid}/plik/{typ}")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> UploadPlik(Guid rowId, string typ, IFormFile file)
    {
        var entity = await _db.OkuciaElementy.FirstOrDefaultAsync(x => x.RowId == rowId);
        if (entity == null) return NotFound("Nie znaleziono elementu okuć.");
        if (file == null || file.Length == 0) return BadRequest("Nie wybrano pliku.");

        var normalizedType = typ.ToLowerInvariant();
        var allowed = normalizedType switch
        {
            "svg" => new[] { ".svg" },
            "dxf" => new[] { ".dxf" },
            "png" => new[] { ".png" },
            "pdf" => new[] { ".pdf" },
            _ => Array.Empty<string>()
        };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(extension)) return BadRequest("Nieprawidłowy typ pliku.");

        var folder = Path.Combine(_environment.ContentRootPath, "App_Data", "Okucia", rowId.ToString("N"));
        Directory.CreateDirectory(folder);
        var fileName = $"{normalizedType}{extension}";
        var fullPath = Path.GetFullPath(Path.Combine(folder, fileName));
        if (!fullPath.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return BadRequest("Nieprawidłowa ścieżka pliku.");

        await using (var stream = System.IO.File.Create(fullPath))
            await file.CopyToAsync(stream);

        // Pliki są poza wwwroot. API udostępnia wyłącznie SVG/PNG przez endpoint poniżej.
        var relative = Path.Combine("App_Data", "Okucia", rowId.ToString("N"), fileName).Replace('\\', '/');
        switch (normalizedType)
        {
            case "svg": entity.SciezkaSVG = relative; break;
            case "dxf": entity.SciezkaDXF = relative; break;
            case "png": entity.SciezkaPNG = relative; break;
        }
        await _db.SaveChangesAsync();
        return Ok(new { path = relative });
    }

    [HttpGet("elementy/{rowId:guid}/podglad/{typ}")]
    public async Task<IActionResult> GetPodglad(Guid rowId, string typ)
    {
        var entity = await _db.OkuciaElementy.AsNoTracking().FirstOrDefaultAsync(x => x.RowId == rowId);
        if (entity == null) return NotFound();
        var relative = typ.ToLowerInvariant() switch
        {
            "svg" => entity.SciezkaSVG,
            "png" => entity.SciezkaPNG,
            _ => null
        };
        if (string.IsNullOrWhiteSpace(relative)) return NotFound();
        var root = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "Okucia"));
        var path = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, relative));
        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(path))
            return NotFound();
        var contentType = typ.Equals("svg", StringComparison.OrdinalIgnoreCase) ? "image/svg+xml" : "image/png";
        return PhysicalFile(path, contentType);
    }
}
