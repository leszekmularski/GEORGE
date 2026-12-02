using System.ComponentModel.DataAnnotations;

namespace GEORGE.Shared.Models
{

    public class OkuciaKategoria
    {
        [Key]
        public Guid RowId { get; set; } = Guid.NewGuid();

        [Required, MaxLength(150)]
        public string Nazwa { get; set; } = string.Empty;

        public int Kolejnosc { get; set; }
        public bool Aktywna { get; set; } = true;

        public ICollection<OkuciaElement> Elementy { get; set; } = new List<OkuciaElement>();
    }
}