// GEORGE.Shared/Models/KonfiguracjaKoloruOkna.cs
using System.ComponentModel.DataAnnotations;

namespace GEORGE.Shared.Models;

public class KonfiguracjaKoloruOkna
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid RowId { get; set; }
    public Guid IdSystemu { get; set; }

    public string? NazwaKoloru { get; set; }
    public string? Uwagi { get; set; }
    public string? TeksturaPath { get; set; }

    public DateTime DataUtworzenia { get; set; } = DateTime.UtcNow;
    public DateTime? DataModyfikacji { get; set; }

    public KonfiguracjaKoloruOkna Clone() => (KonfiguracjaKoloruOkna)MemberwiseClone();
}