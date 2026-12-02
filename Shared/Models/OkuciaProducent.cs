using System.ComponentModel.DataAnnotations;

namespace GEORGE.Shared.Models
{
    public class OkuciaProducent
    {
        [Key]
        public Guid RowId { get; set; } = Guid.NewGuid();

        [Required, MaxLength(200)]
        public string Nazwa { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? AdresWWW { get; set; }

        public bool Aktywny { get; set; } = true;

        public ICollection<OkuciaSystem> Systemy { get; set; } = new List<OkuciaSystem>();
    }
}