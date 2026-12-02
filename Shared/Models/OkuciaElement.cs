using System.ComponentModel.DataAnnotations;

namespace GEORGE.Shared.Models
{
    public class OkuciaElement
    {
        [Key]
        public Guid RowId { get; set; } = Guid.NewGuid();
        public Guid RowIdSystemu { get; set; }
        public Guid RowIdKategorii { get; set; }

        [Required, MaxLength(250)]
        public string Nazwa { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? NumerKatalogowy { get; set; }

        [MaxLength(100)]
        public string? NumerSAP { get; set; }

        [MaxLength(2000)]
        public string? Opis { get; set; }

        // Wymiary i punkt bazowy podawane w milimetrach.
        public decimal? Szerokosc { get; set; }
        public decimal? Wysokosc { get; set; }
        public decimal? Grubosc { get; set; }
        public decimal? PunktBazowyX { get; set; }
        public decimal? PunktBazowyY { get; set; }

        [MaxLength(500)]
        public string? SciezkaSVG { get; set; }

        [MaxLength(500)]
        public string? SciezkaDXF { get; set; }

        [MaxLength(500)]
        public string? SciezkaPNG { get; set; }

        [MaxLength(1000)]
        public string? ZrodloDanych { get; set; }

        public bool Aktywny { get; set; } = true;
        public DateTime DataDodania { get; set; } = DateTime.UtcNow;

        public OkuciaSystem? System { get; set; }
        public OkuciaKategoria? Kategoria { get; set; }
    }
}