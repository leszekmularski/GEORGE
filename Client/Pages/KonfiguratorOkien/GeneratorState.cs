using GEORGE.Client.Pages.Okna;
using GEORGE.Shared.Models;
using GEORGE.Shared.ViewModels;

namespace GEORGE.Client.Pages.KonfiguratorOkien
{
    public class GeneratorState
    {
        public int Id { get; set; }
        public string? IdRegion { get; set; }
        public string? IdRegionWarstwaNizej { get; set; }
        public int ZIndeks { get; set; }

        //----------------------------------------------------------------------------------------
        public List<XPoint>? Wierzcholki { get; set; }
        public List<XPoint>? WierzcholkiWenetrznePodRysunek { get; set; }
        public List<XPoint>? WierzcholkiInner { get; set; } // wewnętrzne wierzchołki, np. dla ramy wartości śą widoczne po wstawieniu modelu, ale nie są widoczne podczas rysowania konturu
        public List<XPoint>? WierzcholkiWartosciNominalne { get; set; }
        public List<ContourSegment>? Kontur { get; set; }
        public List<ContourSegment>? KonturWenetrznyPodRysunek { get; set; }
        public List<ContourSegment>? KonturInner { get; set; } //wewnętrzny kontur, np. dla ramy wartości śą widoczne po wstawieniu modelu, ale nie są widoczne podczas rysowania konturu
        public List<ContourSegment>? KonturSzyby { get; set; } //wewnętrzny kontur, np. dla ramy wartości śą widoczne po wstawieniu modelu, ale nie są widoczne podczas rysowania konturu
        public List<ContourSegment>? KonturOkucia { get; set; } //wewnętrzny kontur, np. dla ramy wartości śą widoczne po wstawieniu modelu, ale nie są widoczne podczas rysowania konturu
        //----------------------------------------------------------------------------------------
        public Guid RowIdSystemu { get; set; }
        public Guid? RowIdModelu { get; set; }
        public MVCKonfModele? MVCKonfModelu { get; set; }
        public KonfModele? WybranyModel { get; set; }
        public string? WybranyKsztalt { get; set; }
        public string? LinieDzielace { get; set; }

        public bool SlupekRuchomyPoLewejStronie { get; set; }
        public bool SlupekRuchomyPoPrawejStronie { get; set; }

        public List<DaneKwadratu>? ListaKwadratow { get; set; }
        public bool ElementLiniowy { get; set; }

        public bool CzyElementJestRama { get; set; } = false;

        public XPoint StaryRegionOrigin { get; set; } = new XPoint(0, 0);

        /// <summary>
        /// Elementy ramy wygenerowane do rysowania
        /// </summary>
        public List<KsztaltElementu> ElementyRamyRysowane { get; set; } = new();

        public Generator? Generator { get; set; }

        // ⭐ NOWE POLA – do stabilnego dopasowania po zmianie wymiarów
        public string? IdMaster { get; set; }
        public string? TypKsztaltu { get; set; }
        public bool Rama { get; set; }

        public PakietSzybowy? SzybyNaRegion { get; set; }

        public OffsetySkrzydlaModel? OffsetySkrzydla { get; set; }

        public class OffsetySkrzydlaModel
        {
            public double OffsetLeft { get; set; }
            public double OffsetRight { get; set; }
            public double OffsetTop { get; set; }
            public double OffsetBottom { get; set; }
        }

        public GeneratorState Clone()
        {
            return new GeneratorState
            {
                Id = this.Id,
                IdRegion = this.IdRegion,
                IdRegionWarstwaNizej = this.IdRegionWarstwaNizej,
                ZIndeks = this.ZIndeks,

                Wierzcholki = this.Wierzcholki?
                    .Select(p => new XPoint(p.X, p.Y))
                    .ToList(),

                WierzcholkiWartosciNominalne = this.WierzcholkiWartosciNominalne?
                    .Select(p => new XPoint(p.X, p.Y))
                    .ToList(),

                WierzcholkiInner = this.WierzcholkiInner?
                    .Select(p => new XPoint(p.X, p.Y))
                    .ToList(),

                WierzcholkiWenetrznePodRysunek = this.WierzcholkiWenetrznePodRysunek?
                    .Select(p => new XPoint(p.X, p.Y))
                    .ToList(),

                Kontur = this.Kontur?.Select(CloneContourSegment).ToList(),
                KonturInner = this.KonturInner?.Select(CloneContourSegment).ToList(),
                KonturOkucia = this.KonturOkucia?.Select(CloneContourSegment).ToList(),
                KonturSzyby = this.KonturSzyby?.Select(CloneContourSegment).ToList(),
                KonturWenetrznyPodRysunek = this.KonturWenetrznyPodRysunek?.Select(CloneContourSegment).ToList(),

                RowIdSystemu = this.RowIdSystemu,
                RowIdModelu = this.RowIdModelu,
                MVCKonfModelu = this.MVCKonfModelu,          // ⚠️ kopia referencji (OK, jeśli immutable)
                WybranyModel = this.WybranyModel,            // ⚠️ kopia referencji (OK, jeśli immutable)
                WybranyKsztalt = this.WybranyKsztalt,
                LinieDzielace = this.LinieDzielace,
                CzyElementJestRama = this.CzyElementJestRama,
                Generator = this.Generator,                  // ⚠️ kopia referencji (OK, jeśli immutable)

                SlupekRuchomyPoLewejStronie = this.SlupekRuchomyPoLewejStronie,
                SlupekRuchomyPoPrawejStronie = this.SlupekRuchomyPoPrawejStronie,

                IdMaster = this.IdMaster,
                TypKsztaltu = this.TypKsztaltu,
                Rama = this.Rama,

                SzybyNaRegion = this.SzybyNaRegion,          // ⚠️ kopia referencji (OK, jeśli immutable)

                ListaKwadratow = this.ListaKwadratow?
                    .Select(q => q.Clone())
                    .ToList(),

                ElementLiniowy = this.ElementLiniowy,

                StaryRegionOrigin = new XPoint(this.StaryRegionOrigin.X, this.StaryRegionOrigin.Y),

                ElementyRamyRysowane = this.ElementyRamyRysowane?
                    .Select(e => e.Clone())
                    .ToList() ?? new List<KsztaltElementu>(),

                OffsetySkrzydla = this.OffsetySkrzydla != null
                ? new OffsetySkrzydlaModel
                {
                    OffsetLeft = this.OffsetySkrzydla.OffsetLeft,
                    OffsetRight = this.OffsetySkrzydla.OffsetRight,
                    OffsetTop = this.OffsetySkrzydla.OffsetTop,
                    OffsetBottom = this.OffsetySkrzydla.OffsetBottom
                }
                : null,
            };
        }

        /// <summary>
        /// Klonuje pojedynczy ContourSegment — z jawnym kopiowaniem Type i IsArcFragment.
        /// </summary>
        private static ContourSegment CloneContourSegment(ContourSegment c)
        {
            if (c == null) return null;

            ContourSegment segement;

            if (c.Type == SegmentType.Arc)
            {
                segement = new ContourSegment(
                    new XPoint(c.Start.X, c.Start.Y),
                    new XPoint(c.End.X, c.End.Y),
                    c.Center.HasValue ? new XPoint(c.Center.Value.X, c.Center.Value.Y) : (XPoint?)null,
                    c.Radius,
                    c.CounterClockwise
                );
            }
            else
            {
                segement = new ContourSegment(
                    new XPoint(c.Start.X, c.Start.Y),
                    new XPoint(c.End.X, c.End.Y)
                );
            }

            // ⭐ Jawne kopiowanie pól, których konstruktor NIE ustawia automatycznie
            segement.Type = c.Type;
            segement.IsArcFragment = c.IsArcFragment;
            segement.Informacja = c.Informacja;

            return segement;
        }

    }
}
