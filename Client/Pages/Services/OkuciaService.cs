using GEORGE.Shared.ViewModels;
using System.Net.Http.Json;

namespace GEORGE.Client.Services;

public class OkuciaService
{
    private readonly HttpClient _http;
    private const string BaseUrl = "api/okucia";

    public OkuciaService(HttpClient http) => _http = http;

    public async Task<List<OkuciaProducentDto>> GetProducenciAsync()
        => await _http.GetFromJsonAsync<List<OkuciaProducentDto>>($"{BaseUrl}/producenci") ?? new();

    public async Task<List<OkuciaSystemDto>> GetSystemyAsync(Guid? rowIdProducenta = null)
    {
        var url = $"{BaseUrl}/systemy";
        if (rowIdProducenta.HasValue) url += $"?rowIdProducenta={rowIdProducenta}";
        return await _http.GetFromJsonAsync<List<OkuciaSystemDto>>(url) ?? new();
    }

    public async Task<List<OkuciaKategoriaDto>> GetKategorieAsync()
        => await _http.GetFromJsonAsync<List<OkuciaKategoriaDto>>($"{BaseUrl}/kategorie") ?? new();

    public async Task<List<OkuciaElementDto>> GetElementyAsync(Guid? rowIdSystemu = null, Guid? rowIdKategorii = null, string? fraza = null)
    {
        var parameters = new List<string>();
        if (rowIdSystemu.HasValue) parameters.Add($"rowIdSystemu={rowIdSystemu}");
        if (rowIdKategorii.HasValue) parameters.Add($"rowIdKategorii={rowIdKategorii}");
        if (!string.IsNullOrWhiteSpace(fraza)) parameters.Add($"fraza={Uri.EscapeDataString(fraza)}");
        var url = $"{BaseUrl}/elementy" + (parameters.Count > 0 ? "?" + string.Join("&", parameters) : "");
        return await _http.GetFromJsonAsync<List<OkuciaElementDto>>(url) ?? new();
    }

    public async Task<Guid> SaveElementAsync(OkuciaElementSaveDto dto)
    {
        var response = await _http.PostAsJsonAsync($"{BaseUrl}/elementy", dto);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<Dictionary<string, Guid>>();
        return result?["rowId"] ?? Guid.Empty;
    }

    public async Task DeleteElementAsync(Guid rowId)
    {
        var response = await _http.DeleteAsync($"{BaseUrl}/elementy/{rowId}");
        response.EnsureSuccessStatusCode();
    }

    public async Task UploadPlikAsync(Guid rowId, string typ, Stream stream, string fileName)
    {
        using var content = new MultipartFormDataContent();
        using var fileContent = new StreamContent(stream);
        content.Add(fileContent, "file", fileName);
        var response = await _http.PostAsync($"{BaseUrl}/elementy/{rowId}/plik/{typ}", content);
        response.EnsureSuccessStatusCode();
    }

    public string GetPodgladUrl(Guid rowId, string typ)
        => $"{BaseUrl}/elementy/{rowId}/podglad/{typ}";
}
