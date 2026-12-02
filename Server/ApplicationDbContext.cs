using GEORGE.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace GEORGE.Server
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<ZleceniaProdukcyjne>? ZleceniaProdukcyjne { get; set; }
        public DbSet<ZleceniaProdukcyjneWew>? ZleceniaProdukcyjneWew { get; set; }
        public DbSet<KartyInstrukcyjne> KartyInstrukcyjne { get; set; }
        public DbSet<RodzajeKartInstrukcyjnych> RodzajeKartInstrukcyjnych { get; set; }
        public DbSet<PlikiZlecenProdukcyjnych> PlikiZlecenProdukcyjnych { get; set; }
        public DbSet<KantowkaDoZlecen>? KantowkaDoZlecen { get; set; }
        public DbSet<SzybyDoZlecen>? SzybyDoZlecen { get; set; }
        public DbSet<LinieProdukcyjne>? LinieProdukcyjne { get; set; }
        public DbSet<ZleceniaNaLinii>? ZleceniaNaLinii { get; set; }
        public DbSet<ZleceniaCzasNaLinieProd>? ZleceniaCzasNaLinieProd { get; set; }
        public DbSet<Pracownicy>? Pracownicy { get; set; }
        public DbSet<Logowania> Logowania => Set<Logowania>();
        public DbSet<RodzajeDzialow> RodzajeDzialow => Set<RodzajeDzialow>();
        public DbSet<Uprawnieniapracownika> Uprawnieniapracownika => Set<Uprawnieniapracownika>();
        public DbSet<PozDoZlecen> PozDoZlecen => Set<PozDoZlecen>();
        public DbSet<ElemetZamDoZlecen> ElemetZamDoZlecen => Set<ElemetZamDoZlecen>();
        public DbSet<ProducenciPodwykonawcy> ProducenciPodwykonawcy => Set<ProducenciPodwykonawcy>();
        public DbSet<ZleceniaProdukcyjneZmianyStatusu> ZleceniaProdukcyjneZmianyStatusu => Set<ZleceniaProdukcyjneZmianyStatusu>();
        public DbSet<KonfSystem> KonfSystem => Set<KonfSystem>();
        public DbSet<SystemyOkienne> SystemyOkienne => Set<SystemyOkienne>();
        public DbSet<KonfModele> KonfModele => Set<KonfModele>();
        public DbSet<KonfModeleElementy> KonfModeleElementy => Set<KonfModeleElementy>();
        public DbSet<KonfPolaczenie> KonfPolaczenie => Set<KonfPolaczenie>();
        public DbSet<WzorceKompletacji> WzorceKompltacji => Set<WzorceKompletacji>(); //Wersja shared: 1.0.1.5 Wersja server:1.1.2.0
        public DbSet<Schody> Schody => Set<Schody>(); //Wersja shared: 1.0.2.4 Wersja server: 1.1.3.4
        public DbSet<Drzwi> Drzwi => Set<Drzwi>(); //Wersja shared: 1.0.2.4 Wersja server: 1.1.3.5
        public DbSet<PakietSzybowy> PakietySzybowe { get; set; } //Wersja shared: 1.0.3.3 Wersja server: 1.1.4.9
        public DbSet<WarstwaSzyby> WarstwySzyby { get; set; } //Wersja shared: 1.0.3.4 Wersja server: 1.1.5.1
        public DbSet<KonfiguracjaKoloruOkna> KonfiguracjeKolorowOkien { get; set; } //Wersja shared: 1.0.3.5 Wersja server: 1.1.5.3

        public DbSet<OkuciaProducent> OkuciaProducenci { get; set; } //Wersja shared: 1.0.3.6 Wersja server: 1.1.5.4
        public DbSet<OkuciaSystem> OkuciaSystemy { get; set; } //Wersja shared: 1.0.3.6 Wersja server: 1.1.5.4
        public DbSet<OkuciaKategoria> OkuciaKategorie { get; set; } //Wersja shared: 1.0.3.6 Wersja server: 1.1.5.4
        public DbSet<OkuciaElement> OkuciaElementy { get; set; } //Wersja shared: 1.0.3.6 Wersja server: 1.1.5.4

        //***********************************************************************************************************************************************************************************************

        public async Task<bool> ZmienDateProdukcji(string rowid, DateTime nowaDataProdukcji)
        {
            // Używamy FirstOrDefaultAsync do wyszukiwania po kolumnie RowId
            var zlec = await ZleceniaProdukcyjne
                .FirstOrDefaultAsync(z => z.RowId == rowid);

            if (zlec == null)
            {
                return false;
            }

            // Aktualizowanie danych
            zlec.DataProdukcji = nowaDataProdukcji;
            zlec.OstatniaZmiana = zlec.OstatniaZmiana + "ZP:[" + DateTime.Now.ToLongDateString() + "]";

            // Zapisanie zmian
            await SaveChangesAsync();
            return true;
        }

        public async Task<bool> ZmienDateProdukcjiWew(string rowid, DateTime nowaDataProdukcji)
        {
            // Używamy FirstOrDefaultAsync do wyszukiwania po kolumnie RowId
            var zlec = await ZleceniaProdukcyjneWew
                .FirstOrDefaultAsync(z => z.RowId == rowid);

            if (zlec == null)
            {
                return false;
            }

            // Aktualizowanie danych
            zlec.DataProdukcji = nowaDataProdukcji;
            zlec.OstatniaZmiana = zlec.OstatniaZmiana + "ZP:[" + DateTime.Now.ToLongDateString() + "]";

            // Zapisanie zmian
            await SaveChangesAsync();
            return true;
        }

        public async Task<bool> ZmienDateRozpoczeciaProdukcji(string rowid, string rowidlinia, DateTime nowaDataProdukcji)
        {
            // Używamy FirstOrDefaultAsync do wyszukiwania po kolumnie RowId
            var zlec = await ZleceniaProdukcyjne
                .FirstOrDefaultAsync(z => z.RowId == rowid);

            if (zlec == null)
            {
                return false;
            }

            var zlecNaLinii = await ZleceniaNaLinii
           .FirstOrDefaultAsync(z => z.RowIdZleceniaProdukcyjne == rowid && z.RowIdLinieProdukcyjne == rowidlinia);

            if (zlecNaLinii != null)
            {

                // Aktualizowanie danych
                if (zlec.DataRozpProdukcji == DateTime.MinValue || (nowaDataProdukcji == DateTime.MinValue && zlecNaLinii.DataRozpProdukcjiNaLinii == zlec.DataRozpProdukcji))
                {
                    zlec.DataRozpProdukcji = nowaDataProdukcji;
                    zlec.OstatniaZmiana = zlec.OstatniaZmiana + "ZP/RZOP.P.:[" + DateTime.Now.ToLongDateString() + "]";
                    zlec.ProcentWykonania = nowaDataProdukcji != DateTime.MinValue ? 10 : 0;
                }

                zlecNaLinii.DataRozpProdukcjiNaLinii = nowaDataProdukcji;
                zlecNaLinii.OstatniaZmiana = "Ostatnia zmiana [Data rozpocz. produkcji]: " + DateTime.Now.ToLongDateString();
            }

            // Zapisanie zmian
            await SaveChangesAsync();

            return true;
        }

        public async Task<bool> ZmienDateRozpoczeciaProdukcjiWew(string rowid, string rowidlinia, DateTime nowaDataProdukcji)
        {
            // Używamy FirstOrDefaultAsync do wyszukiwania po kolumnie RowId
            var zlec = await ZleceniaProdukcyjneWew
                .FirstOrDefaultAsync(z => z.RowId != rowid);

            if (zlec == null)
            {
                return false;
            }

            // Aktualizowanie danych

            var zlecNaLinii = await ZleceniaNaLinii
            .FirstOrDefaultAsync(z => z.RowIdZleceniaProdukcyjne == rowid && z.RowIdLinieProdukcyjne == rowidlinia);

            if (zlecNaLinii != null)
            {

                // Aktualizowanie danych
                if (zlec.DataRozpProdukcji == DateTime.MinValue || (nowaDataProdukcji == DateTime.MinValue && zlecNaLinii.DataRozpProdukcjiNaLinii == zlec.DataRozpProdukcji))
                {
                    zlec.DataRozpProdukcji = nowaDataProdukcji;
                    zlec.OstatniaZmiana = zlec.OstatniaZmiana + "ZP/RZOP.P.:[" + DateTime.Now.ToLongDateString() + "]";
                    zlec.ProcentWykonania = nowaDataProdukcji != DateTime.MinValue ? 10 : 0;
                }

                zlecNaLinii.DataRozpProdukcjiNaLinii = nowaDataProdukcji;
            }

            // Zapisanie zmian
            await SaveChangesAsync();
            return true;
        }
        public async Task<bool> ZmienNazwePliku(long id, string nazwaPliku)
        {
            var plik = await PlikiZlecenProdukcyjnych.FindAsync(id);
            if (plik == null)
            {
                return false;
            }

            plik.OryginalnaNazwaPliku = nazwaPliku;
            plik.DataZapisu = DateTime.Now;
            plik.IloscPobranPliku = 0; // Zeruje ilość pobrań po zmianie nazwy pliku
            plik.DataPierwszegoPobrania = DateTime.MinValue; // Zeruje datę pierwszego pobrania
            plik.OstatniaZmiana = "Zmiana. Uwagi: " + DateTime.Now.ToLongDateString();
            await SaveChangesAsync();
            return true;
        }
        public async Task<bool> ZmienUwage(long id, string uwaga)
        {
            var plik = await PlikiZlecenProdukcyjnych.FindAsync(id);
            if (plik == null)
            {
                return false;
            }

            plik.Uwagi = uwaga;
            plik.OstatniaZmiana = "Zmiana. Uwagi: " + DateTime.Now.ToLongDateString();
            await SaveChangesAsync();
            return true;
        }
        public async Task<bool> ZmienWidocznosc(long id, bool widocznosc)
        {
            var plik = await PlikiZlecenProdukcyjnych.FindAsync(id);
            if (plik == null)
            {
                return false;
            }

            plik.WidocznyDlaWszystkich = widocznosc;
            plik.OstatniaZmiana = "Zmiana. Widoczności pliku: " + DateTime.Now.ToLongDateString();
            await SaveChangesAsync();
            return true;
        }
        public async Task<bool> ZwiekszLicznikPobranPliku(long id)
        {
            var plik = await PlikiZlecenProdukcyjnych.FindAsync(id);
            if (plik == null)
            {
                return false;
            }

            plik.IloscPobranPliku = plik.IloscPobranPliku + 1;
            plik.DataOstatniegoPobrania = DateTime.Now;
            if (plik.DataPierwszegoPobrania == DateTime.MinValue) plik.DataPierwszegoPobrania = DateTime.Now;

            if (plik.IloscPobranPliku == 0)
                plik.DataPierwszegoPobrania = DateTime.MinValue;

            await SaveChangesAsync();
            return true;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<PakietSzybowy>()
                .HasMany(p => p.Warstwy)
                .WithOne()
                .HasForeignKey(w => w.PakietSzybowyId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PakietSzybowy>()
                .HasIndex(p => p.Nazwa);

            modelBuilder.Entity<RodzajeKartInstrukcyjnych>()
             .HasIndex(r => r.NumerRodzajuKart)
             .IsUnique();

            modelBuilder.Entity<KonfiguracjaKoloruOkna>()
            .HasIndex(k => k.RowId)
            .IsUnique(); // zakładamy jedną konfigurację na dany RowId

            modelBuilder.Entity<OkuciaProducent>()
            .HasMany(x => x.Systemy)
            .WithOne(x => x.Producent)
            .HasForeignKey(x => x.RowIdProducenta)
            .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OkuciaSystem>()
                .HasMany(x => x.Elementy)
                .WithOne(x => x.System)
                .HasForeignKey(x => x.RowIdSystemu)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OkuciaKategoria>()
                .HasMany(x => x.Elementy)
                .WithOne(x => x.Kategoria)
                .HasForeignKey(x => x.RowIdKategorii)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OkuciaElement>()
                .HasIndex(x => new { x.RowIdSystemu, x.NumerKatalogowy });
        }
    }
}