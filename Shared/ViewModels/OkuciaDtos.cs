namespace GEORGE.Shared.ViewModels;

public sealed class OkuciaProducentDto
{
    public Guid RowId { get; set; }
    public string Nazwa { get; set; } = string.Empty;
    public string? AdresWWW { get; set; }
    public bool Aktywny { get; set; }
}

public sealed class OkuciaSystemDto
{
    public Guid RowId { get; set; }
    public Guid RowIdProducenta { get; set; }
    public string Nazwa { get; set; } = string.Empty;
    public string? Opis { get; set; }
    public bool Aktywny { get; set; }
    public string? NazwaProducenta { get; set; }
}

public sealed class OkuciaKategoriaDto
{
    public Guid RowId { get; set; }
    public string Nazwa { get; set; } = string.Empty;
    public int Kolejnosc { get; set; }
    public bool Aktywna { get; set; }
}

public sealed class OkuciaElementDto
{
    public Guid RowId { get; set; }
    public Guid RowIdSystemu { get; set; }
    public Guid RowIdKategorii { get; set; }
    public string Nazwa { get; set; } = string.Empty;
    public string? NumerKatalogowy { get; set; }
    public string? NumerSAP { get; set; }
    public string? Opis { get; set; }
    public decimal? Szerokosc { get; set; }
    public decimal? Wysokosc { get; set; }
    public decimal? Grubosc { get; set; }
    public decimal? PunktBazowyX { get; set; }
    public decimal? PunktBazowyY { get; set; }
    public string? SciezkaSVG { get; set; }
    public string? SciezkaDXF { get; set; }
    public string? SciezkaPNG { get; set; }
    public string? ZrodloDanych { get; set; }
    public bool Aktywny { get; set; }
    public DateTime DataDodania { get; set; }
    public string? NazwaSystemu { get; set; }
    public string? NazwaKategorii { get; set; }
}

public sealed class OkuciaElementSaveDto
{
    public Guid? RowId { get; set; }
    public Guid RowIdSystemu { get; set; }
    public Guid RowIdKategorii { get; set; }
    public string Nazwa { get; set; } = string.Empty;
    public string? NumerKatalogowy { get; set; }
    public string? NumerSAP { get; set; }
    public string? Opis { get; set; }
    public decimal? Szerokosc { get; set; }
    public decimal? Wysokosc { get; set; }
    public decimal? Grubosc { get; set; }
    public decimal? PunktBazowyX { get; set; }
    public decimal? PunktBazowyY { get; set; }
    public string? ZrodloDanych { get; set; }
    public bool Aktywny { get; set; } = true;
}
