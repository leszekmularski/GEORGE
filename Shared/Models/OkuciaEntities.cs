
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GEORGE.Shared.Models;

public class OkuciaProducent
{
    [Key]
    public int RowId { get; set; }

    [Required, MaxLength(100)]
    public string Nazwa { get; set; } = "";

    [MaxLength(300)]
    public string? AdresWWW { get; set; }

    public bool Aktywny { get; set; } = true;

    public ICollection<OkuciaSystem> Systemy { get; set; }
        = new List<OkuciaSystem>();
}

public class OkuciaSystem
{
    [Key]
    public int RowId { get; set; }

    public int RowIdProducenta { get; set; }

    [Required, MaxLength(120)]
    public string Nazwa { get; set; } = "";

    [MaxLength(500)]
    public string? Opis { get; set; }

    public bool Aktywny { get; set; } = true;

    [ForeignKey(nameof(RowIdProducenta))]
    public OkuciaProducent? Producent { get; set; }

    public ICollection<OkuciaElement> Elementy { get; set; }
        = new List<OkuciaElement>();
}

public class OkuciaKategoria
{
    [Key]
    public int RowId { get; set; }

    [Required, MaxLength(100)]
    public string Nazwa { get; set; } = "";

    public int Kolejnosc { get; set; }

    public bool Aktywna { get; set; } = true;

    public ICollection<OkuciaElement> Elementy { get; set; }
        = new List<OkuciaElement>();
}

public class OkuciaElement
{
    [Key]
    public int RowId { get; set; }

    public int RowIdSystemu { get; set; }

    public int RowIdKategorii { get; set; }

    [Required, MaxLength(150)]
    public string Nazwa { get; set; } = "";

    [MaxLength(100)]
    public string? NumerKatalogowy { get; set; }

    [MaxLength(100)]
    public string? NumerSAP { get; set; }

    [MaxLength(500)]
    public string? Opis { get; set; }

    // Wymiary elementu w mm
    [Column(TypeName = "decimal(10,2)")]
    public decimal Szerokosc { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Wysokosc { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Grubosc { get; set; }

    // Lokalny punkt bazowy okucia w mm
    [Column(TypeName = "decimal(10,2)")]
    public decimal PunktBazowyX { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal PunktBazowyY { get; set; }

    // Pliki przechowywane poza publicznym wwwroot
    [MaxLength(500)]
    public string? SciezkaSVG { get; set; }

    [MaxLength(500)]
    public string? SciezkaDXF { get; set; }

    [MaxLength(500)]
    public string? SciezkaPNG { get; set; }

    // Informacja o pochodzeniu danych
    [MaxLength(500)]
    public string? ZrodloDanych { get; set; }

    public bool Aktywny { get; set; } = true;

    public DateTime DataDodania { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(RowIdSystemu))]
    public OkuciaSystem? System { get; set; }

    [ForeignKey(nameof(RowIdKategorii))]
    public OkuciaKategoria? Kategoria { get; set; }
}
