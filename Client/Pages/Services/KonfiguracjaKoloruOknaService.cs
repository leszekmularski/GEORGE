using GEORGE.Shared.Models;
using System.Net.Http.Json;
using System.Text.Json;

namespace GEORGE.Client.Services;

public class KonfiguracjaKoloruOknaService
{
    private readonly HttpClient _http;

    private readonly List<KonfiguracjaKoloruOkna> _cache = new();
    private bool _loaded;

    public event Action? OnChange;

    private const string BaseUrl = "api/konfiguracja-kolorow-okien";

    public KonfiguracjaKoloruOknaService(HttpClient http) => _http = http;

    public async Task EnsureLoadedAsync()
    {
        if (_loaded) return;
        await RefreshAsync();
        _loaded = true;
    }

    public async Task RefreshAsync()
    {
        var items = await _http.GetFromJsonAsync<List<KonfiguracjaKoloruOkna>>(BaseUrl)
                    ?? new List<KonfiguracjaKoloruOkna>();
        _cache.Clear();
        _cache.AddRange(items);
        NotifyChange();
    }

    public IReadOnlyList<KonfiguracjaKoloruOkna> GetAll() => _cache;

    public KonfiguracjaKoloruOkna? GetByRowId(Guid rowId) =>
        _cache.FirstOrDefault(x => x.RowId == rowId);

    public async Task<KonfiguracjaKoloruOkna> SaveAsync(KonfiguracjaKoloruOkna entity)
    {
        // Upsert po RowId – jeden rekord per RowId
        var resp = await _http.PutAsJsonAsync($"{BaseUrl}/by-row/{entity.RowId}", entity);
        resp.EnsureSuccessStatusCode();
        var saved = await resp.Content.ReadFromJsonAsync<KonfiguracjaKoloruOkna>() ?? entity;
        await RefreshAsync();
        return saved;
    }

    public async Task DeleteAsync(Guid rowId)
    {
        var resp = await _http.DeleteAsync($"{BaseUrl}/by-row/{rowId}");
        if (resp.StatusCode != System.Net.HttpStatusCode.NotFound)
            resp.EnsureSuccessStatusCode();
        await RefreshAsync();
    }

    public async Task<string> SaveTextureAsync(Guid rowId, byte[] bytes)
    {
        var dto = new { Base64 = Convert.ToBase64String(bytes) };
        var resp = await _http.PostAsJsonAsync($"{BaseUrl}/upload-texture/{rowId}", dto);
        resp.EnsureSuccessStatusCode();

        // ⭐ Czytamy obiekt, nie string
        var result = await resp.Content.ReadFromJsonAsync<TextureResponseDto>();
        var path = result?.Path ?? "";

        var cached = _cache.FirstOrDefault(x => x.RowId == rowId);
        if (cached is not null) cached.TeksturaPath = path;
        NotifyChange();
        return path;
    }

    private class TextureResponseDto
    {
        public string Path { get; set; } = "";
    }

    public async Task<string> ImportToServerAsync(string json, bool replaceAll)
    {
        List<KonfiguracjaKoloruOkna>? items;
        try
        {
            items = JsonSerializer.Deserialize<List<KonfiguracjaKoloruOkna>>(
                json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Nieprawidłowy JSON: {ex.Message}", ex);
        }

        if (items is null || items.Count == 0)
            throw new InvalidOperationException("Brak danych do importu.");

        var url = $"{BaseUrl}/IMPORT?replaceAll={(replaceAll ? "true" : "false")}";
        var resp = await _http.PostAsJsonAsync(url, items);
        resp.EnsureSuccessStatusCode();
        await RefreshAsync();

        return $"Zaimportowano {items.Count} rekordów.";
    }

    public string ExportJson()
    {
        return JsonSerializer.Serialize(_cache,
            new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task ResetAsync()
    {
        var resp = await _http.PostAsync($"{BaseUrl}/RESET", null);
        resp.EnsureSuccessStatusCode();
        await RefreshAsync();
    }

    private void NotifyChange() => OnChange?.Invoke();
}