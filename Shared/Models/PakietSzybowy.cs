using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GEORGE.Shared.Models
{
    public enum TypWarstwy { Szyba, Ramka }

    public enum RodzajSzyby
    {
        Float, Hartowane, Laminowane, Niskoemisyjne,
        Refleksyjne, Barwione, Dźwiękochłonne, Antysloneczne, Inne
    }

    public enum RodzajRamki { Aluminiowa, Stalowa, WarmEdge, TGI, Ultimate, Advance, Inna }

    public enum GazWRamce { Powietrze, Argon, Krypton, Ksenon }

    [Table("PakietySzybowe")]
    public class PakietSzybowy
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required, MaxLength(200)]
        public string Nazwa { get; set; } = "";

        [MaxLength(1000)]
        public string Opis { get; set; } = "";

        public bool Aktywny { get; set; } = true;

        // Parametry cieplno-optyczne
        public double Ug { get; set; }
        public double Lt { get; set; }
        public double g { get; set; }
        public double Rw { get; set; }
        public double CenaZaM2 { get; set; }

        public DateTime DataUtworzenia { get; set; } = DateTime.UtcNow;
        public DateTime DataModyfikacji { get; set; } = DateTime.UtcNow;
        public Guid? SystemOkienId { get; set; } = Guid.Empty;

        public List<WarstwaSzyby> Warstwy { get; set; } = new();

        // ── Kolor szyby (wizualizacja na canvasie) ──
        [MaxLength(7)]
        public string KolorHex { get; set; } = "#0d6efd";

        public double KolorAlpha { get; set; } = 0.18;

        [NotMapped]
        public string KolorRgba
        {
            get
            {
                var (r, g, b) = ParseHex(KolorHex);
                var a = Math.Clamp(KolorAlpha, 0, 1)
                            .ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
                return $"rgba({r}, {g}, {b}, {a})";
            }
        }

        [NotMapped]
        public string KolorCiemniejszyHex
        {
            get
            {
                var (r, g, b) = ParseHex(KolorHex);
                // przyciemnij ~35% — do obrysu chipu / tekstu
                r = (int)(r * 0.65);
                g = (int)(g * 0.65);
                b = (int)(b * 0.65);
                return $"#{r:X2}{g:X2}{b:X2}";
            }
        }

        private static (int R, int G, int B) ParseHex(string? hex)
        {
            // Wspiera #RGB i #RRGGBB; fallback #0d6efd
            if (string.IsNullOrWhiteSpace(hex)) return (13, 110, 253);
            hex = hex.TrimStart('#');
            try
            {
                if (hex.Length == 3)
                {
                    int r = Convert.ToInt32($"{hex[0]}{hex[0]}", 16);
                    int g = Convert.ToInt32($"{hex[1]}{hex[1]}", 16);
                    int b = Convert.ToInt32($"{hex[2]}{hex[2]}", 16);
                    return (r, g, b);
                }
                if (hex.Length == 6)
                {
                    int r = Convert.ToInt32(hex.Substring(0, 2), 16);
                    int g = Convert.ToInt32(hex.Substring(2, 2), 16);
                    int b = Convert.ToInt32(hex.Substring(4, 2), 16);
                    return (r, g, b);
                }
            }
            catch { /* fallback */ }
            return (13, 110, 253);
        }

        [NotMapped]
        public double GruboscCalkowita => Warstwy?.Sum(w => w.Grubosc) ?? 0;

        [NotMapped]
        public int LiczbaSzyb => Warstwy?.Count(w => w.Typ == TypWarstwy.Szyba) ?? 0;

        [NotMapped]
        public string Etykieta =>
            Warstwy == null || !Warstwy.Any()
                ? "(Wstaw pakiet szybowy)"
                : string.Join("/", Warstwy.OrderBy(w => w.Kolejnosc)
                                          .Select(w => w.Grubosc.ToString("0.#")));

        public PakietSzybowy Clone()
        {
            var clone = (PakietSzybowy)MemberwiseClone();
            clone.Warstwy = Warstwy?.Select(w => w.Clone()).ToList() ?? new();
            return clone;
        }

        public PakietSzybowy CloneWithNewId()
        {
            var c = Clone();
            c.Id = Guid.NewGuid();
            c.Nazwa = $"{Nazwa} (kopia)";
            foreach (var w in c.Warstwy) { w.Id = Guid.NewGuid(); w.PakietSzybowyId = c.Id; }
            return c;
        }
    }

    [Table("WarstwySzyby")]
    public class WarstwaSzyby
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PakietSzybowyId { get; set; }
        public int Kolejnosc { get; set; }

        public TypWarstwy Typ { get; set; } = TypWarstwy.Szyba;
        public double Grubosc { get; set; } = 4.0;
        public RodzajSzyby RodzajSzyby { get; set; } = RodzajSzyby.Float;
        [MaxLength(100)] public string? Powloka { get; set; }
        [MaxLength(50)] public string? Kolor { get; set; }
        public RodzajRamki RodzajRamki { get; set; } = RodzajRamki.Aluminiowa;
        public GazWRamce Gaz { get; set; } = GazWRamce.Argon;

        [MaxLength(100)] public string? Producent { get; set; }
        [MaxLength(500)] public string? Uwagi { get; set; }

        public WarstwaSzyby Clone() => (WarstwaSzyby)MemberwiseClone();
    }
}