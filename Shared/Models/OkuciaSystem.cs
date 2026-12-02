using System.ComponentModel.DataAnnotations;

namespace GEORGE.Shared.Models
{

    public class OkuciaSystem
    {
        [Key]
        public Guid RowId { get; set; } = Guid.NewGuid();
        public Guid RowIdProducenta { get; set; }

        [Required, MaxLength(200)]
        public string Nazwa { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Opis { get; set; }

        public bool Aktywny { get; set; } = true;

        public OkuciaProducent? Producent { get; set; }
        public ICollection<OkuciaElement> Elementy { get; set; } = new List<OkuciaElement>();
    }
}