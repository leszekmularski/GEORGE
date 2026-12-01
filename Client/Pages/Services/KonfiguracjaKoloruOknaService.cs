
using GEORGE.Shared.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GEORGE.Client.Services;

public class KonfiguracjaKoloruOknaService
{
    private readonly HttpClient _http;

    private const string BaseUrl = "api/konfiguracja-kolorow-okien";

    private readonly Dictionary<Guid, List<KonfiguracjaKoloruOkna>> _cache = new();
    private readonly HashSet<Guid> _loadedSystems = new();

    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public event Action? OnChange;

    public KonfiguracjaKoloruOknaService(HttpClient http)
    {
        _http = http;
    }

    // =========================================================
    // ŁADOWANIE DANYCH
    // =========================================================

    public async Task EnsureLoadedAsync(Guid systemId)
    {
        ValidateSystemId(systemId);

        if (_loadedSystems.Contains(systemId))
            return;

        await RefreshAsync(systemId);
    }

    public async Task RefreshAsync(Guid systemId)
    {
        ValidateSystemId(systemId);

        await _semaphore.WaitAsync();

        try
        {
            var url = $"{BaseUrl}?systemId={systemId}";

            var items = await _http.GetFromJsonAsync<List<KonfiguracjaKoloruOkna>>(url)
                        ?? new List<KonfiguracjaKoloruOkna>();

            // Dodatkowa kontrola po stronie klienta.
            var scopedItems = items
                .Where(x => x.IdSystemu == systemId)
                .OrderBy(x => x.NazwaKoloru)
                .Select(x => x.Clone())
                .ToList();

            _cache[systemId] = scopedItems;
            _loadedSystems.Add(systemId);
        }
        finally
        {
            _semaphore.Release();
        }

        NotifyChange();
    }

    // =========================================================
    // ODCZYT CACHE
    // =========================================================

    public IReadOnlyList<KonfiguracjaKoloruOkna> GetAll(Guid systemId)
    {
        ValidateSystemId(systemId);

        if (!_cache.TryGetValue(systemId, out var items))
            return Array.Empty<KonfiguracjaKoloruOkna>();

        return items.Select(x => x.Clone()).ToList();
    }

    public KonfiguracjaKoloruOkna? GetByRowId(
        Guid rowId,
        Guid systemId)
    {
        ValidateSystemId(systemId);

        if (rowId == Guid.Empty)
            return null;

        if (!_cache.TryGetValue(systemId, out var items))
            return null;

        var item = items.FirstOrDefault(x =>
            x.RowId == rowId &&
            x.IdSystemu == systemId);

        return item?.Clone();
    }

    // =========================================================
    // ZAPIS / AKTUALIZACJA PO RowId
    // =========================================================

    public async Task<KonfiguracjaKoloruOkna> SaveAsync(
        KonfiguracjaKoloruOkna entity)
    {
        if (entity == null)
            throw new ArgumentNullException(nameof(entity));

        ValidateSystemId(entity.IdSystemu);

        if (entity.RowId == Guid.Empty)
            throw new InvalidOperationException("RowId koloru nie może być pusty.");

        var systemId = entity.IdSystemu;

        // Nie pozwalamy zapisać obiektu przypisanego do innego systemu.
        var existing = GetByRowId(entity.RowId, systemId);

        var url = $"{BaseUrl}/by-row/{entity.RowId}?systemId={systemId}";

        var resp = await _http.PutAsJsonAsync(url, entity);
        resp.EnsureSuccessStatusCode();

        var saved = await resp.Content.ReadFromJsonAsync<KonfiguracjaKoloruOkna>()
                    ?? throw new InvalidOperationException(
                        "Serwer nie zwrócił zapisanej konfiguracji koloru.");

        if (saved.RowId != entity.RowId || saved.IdSystemu != systemId)
            throw new InvalidOperationException(
                "Serwer zwrócił konfigurację przypisaną do niewłaściwego systemu.");

        await RefreshAsync(systemId);

        return saved;
    }

    // =========================================================
    // USUWANIE PO RowId
    // =========================================================

    public async Task DeleteAsync(Guid rowId, Guid systemId)
    {
        ValidateSystemId(systemId);

        if (rowId == Guid.Empty)
            throw new InvalidOperationException("RowId koloru nie może być pusty.");

        var url = $"{BaseUrl}/by-row/{rowId}?systemId={systemId}";

        var resp = await _http.DeleteAsync(url);

        if (resp.StatusCode != HttpStatusCode.NotFound)
            resp.EnsureSuccessStatusCode();

        await RefreshAsync(systemId);
    }

    // =========================================================
    // ZAPIS TEKSTURY
    // =========================================================

    public async Task<string> SaveTextureAsync(
        Guid rowId,
        Guid systemId,
        byte[] bytes)
    {
        ValidateSystemId(systemId);

        if (rowId == Guid.Empty)
            throw new InvalidOperationException("RowId koloru nie może być pusty.");

        if (bytes == null || bytes.Length == 0)
            throw new InvalidOperationException("Plik tekstury jest pusty.");

        if (bytes.Length > 20_000_000)
            throw new InvalidOperationException("Tekstura przekracza limit 20 MB.");

        var dto = new TextureUploadDto
        {
            Base64 = Convert.ToBase64String(bytes)
        };

        var url = $"{BaseUrl}/upload-texture/{rowId}?systemId={systemId}";

        var resp = await _http.PostAsJsonAsync(url, dto);
        resp.EnsureSuccessStatusCode();

        var result = await resp.Content.ReadFromJsonAsync<TextureResponseDto>();

        if (result == null || string.IsNullOrWhiteSpace(result.Path))
            throw new InvalidOperationException(
                "Serwer nie zwrócił ścieżki zapisanej tekstury.");

        await RefreshAsync(systemId);

        return result.Path;
    }

    // =========================================================
    // IMPORT DLA JEDNEGO SYSTEMU
    // =========================================================

    public async Task<string> ImportToServerAsync(
        string json,
        bool replaceAll,
        Guid systemId)
    {
        ValidateSystemId(systemId);

        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidOperationException("Brak danych do importu.");

        List<KonfiguracjaKoloruOkna>? items;

        try
        {
            items = JsonSerializer.Deserialize<List<KonfiguracjaKoloruOkna>>(
                json,
                JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"Nieprawidłowy JSON: {ex.Message}", ex);
        }

        if (items == null || items.Count == 0)
            throw new InvalidOperationException("Brak danych do importu.");

        // Kontrola, czy import nie zawiera kolorów innego systemu.
        foreach (var item in items)
        {
            if (item.IdSystemu != Guid.Empty &&
                item.IdSystemu != systemId)
            {
                throw new InvalidOperationException(
                    $"Kolor '{item.NazwaKoloru}' należy do innego systemu.");
            }

            item.IdSystemu = systemId;

            if (item.RowId == Guid.Empty)
                item.RowId = Guid.NewGuid();
        }

        // RowId musi być unikalny w obrębie importu.
        var duplicate = items
            .GroupBy(x => x.RowId)
            .FirstOrDefault(g => g.Count() > 1);

        if (duplicate != null)
            throw new InvalidOperationException(
                $"Powielony RowId w pliku importu: {duplicate.Key}");

        var url =
            $"{BaseUrl}/IMPORT?systemId={systemId}&replaceAll={replaceAll.ToString().ToLowerInvariant()}";

        var resp = await _http.PostAsJsonAsync(url, items);
        resp.EnsureSuccessStatusCode();

        await RefreshAsync(systemId);

        return $"Zaimportowano {items.Count} rekordów.";
    }

    // =========================================================
    // EKSPORT DLA JEDNEGO SYSTEMU
    // =========================================================

    public string ExportJson(Guid systemId)
    {
        ValidateSystemId(systemId);

        var items = GetAll(systemId);

        return JsonSerializer.Serialize(items, JsonOptions);
    }

    // =========================================================
    // RESET TYLKO JEDNEGO SYSTEMU
    // =========================================================

    public async Task ResetAsync(Guid systemId)
    {
        ValidateSystemId(systemId);

        var url = $"{BaseUrl}/RESET?systemId={systemId}";

        var resp = await _http.PostAsync(url, null);
        resp.EnsureSuccessStatusCode();

        await RefreshAsync(systemId);
    }

    // Alias o czytelniejszej nazwie.
    public Task DeleteBySystemAsync(Guid systemId)
    {
        return ResetAsync(systemId);
    }

    // =========================================================
    // POMOCNICZE
    // =========================================================

    private static void ValidateSystemId(Guid systemId)
    {
        if (systemId == Guid.Empty)
            throw new InvalidOperationException(
                "IdSystemu nie może być pusty.");
    }

    private void NotifyChange()
    {
        OnChange?.Invoke();
    }

    private class TextureUploadDto
    {
        public string Base64 { get; set; } = "";
    }

    private class TextureResponseDto
    {
        public string Path { get; set; } = "";
    }
}