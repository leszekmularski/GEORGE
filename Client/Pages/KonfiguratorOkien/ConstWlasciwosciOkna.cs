using GEORGE.Shared.Models;
using GEORGE.Shared.ViewModels;

namespace GEORGE.Client.Pages.KonfiguratorOkien
{
    public class ConstWlasciwosciOkna
    {
        public int IdZmiany { get; set; }
        public List<XPoint>? Wierzcholki { get; set; }
        public List<XPoint>? WierzcholkiWartosciNominalne { get; set; }
        public List<XPoint>? WierzcholkiInner { get; set; }
        public List<ContourSegment> Kontur { get; set; }
        public List<ContourSegment> KonturInner { get; set; }
        public List<ContourSegment>? KonturSzyby { get; set; }
        public List<ContourSegment>? KonturOkucia { get; set; }
        public MVCKonfModele? MVCKonfModelu { get; set; }
        public KonfModele? WybranyModel { get; set; }
        public List<DaneKwadratu>? ListaKwadratow { get; set; }
        public double Szerokosc { get; set; } = 0;
        public double Wysokosc { get; set; } = 0;
        public double HeightLeft { get; set; } = 0;
        public double HeightRight { get; set; } = 0;

        // POPRAWIONE: Dodaj inicjalizację
        public List<EditableProperty> EditableProperties { get; set; } = new();

        public string KolorZewnetrzny { get; set; } = "sosna.jpg";
        public string KolorWewnetrzny { get; set; } = "sosna.jpg";
        public string GuidKolorZewnetrzny { get; set; } = "Images/RAL9016.jpg"; // domyślny kolor zewnętrzny
        public string GuidKolorWewnetrzny { get; set; } = "Images/RAL9016.jpg"; // domyślny kolor wewnętrzny
        public string KolorUszczelkiSzyby { get; set; }
        public string TypSzyby { get; set; }
        public float GruboscPakietu { get; set; }
        public float WspolczynnikPrzepuszczalnosciCieplaSzyby { get; set; }
        public float WspolczynnikPrzepuszczalnosciCieplaOkna { get; set; }
        public string TypKlamki { get; set; }
        public string TypUszczelek { get; set; }
        public string TypOslonPrzeciwsłonecznych { get; set; }
        public string TypMontazu { get; set; }

        public const string DomyslnyKolorZewnetrzny = "RAL9016.jpg";
        public const string DomyslnyKolorWewnetrzny = "RAL9016.jpg";
        public const string DomyslnyKolorUszczelkiSzyby = "Przezroczysta";
        public const string DomyslnyTypSzyby = "Standardowa";
        public const string DomyslnyTypKlamki = "Standardowa";
        public const string DomyslnyTypUszczelek = "Standardowe";
        public const string DomyslnyTypOslonPrzeciwsłonecznych = "Brak";
        public const string DomyslnyTypMontazu = "Standard";
        public string Komunikaty { get; set; }

        public ConstWlasciwosciOkna()
        {
            IdZmiany = 0;
            Wierzcholki = new List<XPoint>();
            WierzcholkiWartosciNominalne = new List<XPoint>();
            WierzcholkiInner = new List<XPoint>();
            Kontur = new List<ContourSegment>();
            KonturInner = new List<ContourSegment>();
            KonturSzyby = new List<ContourSegment>();
            KonturOkucia = new List<ContourSegment>();
            MVCKonfModelu = new MVCKonfModele();
            WybranyModel = new KonfModele();
            ListaKwadratow = new List<DaneKwadratu>();
            Szerokosc = 1250;
            Wysokosc = 1000;
            EditableProperties = new List<EditableProperty>();
            KolorZewnetrzny = DomyslnyKolorZewnetrzny;
            KolorWewnetrzny = DomyslnyKolorWewnetrzny;
            KolorUszczelkiSzyby = DomyslnyKolorUszczelkiSzyby;
            TypSzyby = DomyslnyTypSzyby;
            GruboscPakietu = 0;
            WspolczynnikPrzepuszczalnosciCieplaSzyby = 0;
            WspolczynnikPrzepuszczalnosciCieplaOkna = 0;
            TypKlamki = DomyslnyTypKlamki;
            TypUszczelek = DomyslnyTypUszczelek;
            TypOslonPrzeciwsłonecznych = DomyslnyTypOslonPrzeciwsłonecznych;
            TypMontazu = DomyslnyTypMontazu;
            Komunikaty = string.Empty;
        }

        /// <summary>
        /// Pobiera wartość właściwości po indeksie
        /// </summary>
        public double GetPropertyValue(int index)
        {
            if (EditableProperties == null || index < 0 || index >= EditableProperties.Count)
                return 0;

            return EditableProperties[index].Value;
        }

        /// <summary>
        /// Sprawdza, czy właściwość jest "pozycją podziału" linii (pionowej lub poziomej).
        /// Zwraca false dla:
        /// - właściwości tylko do odczytu
        /// - linii skośnych (IsSkosna == true)
        /// - właściwości X2, Y2, Kąt (zwraca true tylko dla X1 i Y1)
        /// </summary>
        public bool GetLinia(int index)
        {
            if (EditableProperties == null || index < 0 || index >= EditableProperties.Count)
                return false;
            if (EditableProperties[index].IsReadOnly)
                return false;

            var prop = EditableProperties[index];

            // Wyklucz skośne
            if (prop.IsSkosna) return false;

            // Sprawdź, czy to linia
            if (string.IsNullOrEmpty(prop.NazwaObiektu) ||
                !prop.NazwaObiektu.ToLower().Contains("linia"))
                return false;

            var label = prop.Label?.ToLower() ?? "";

            // ⭐ Dla PIONOWEJ — zwróć true tylko dla X1
            if (prop.IsPionowa)
                return label.StartsWith("x1") || label.Contains("w osi x1");

            // ⭐ Dla POZIOMEJ — zwróć true tylko dla Y1
            if (prop.IsPozioma)
                return label.StartsWith("y1") || label.Contains("w osi y1");

            return false;
        }

        /// <summary>
        /// Sprawdza czy właściwość jest tylko do odczytu
        /// </summary>
        public bool IsPropertyReadOnly(int index)
        {
            if (EditableProperties == null || index < 0 || index >= EditableProperties.Count)
                return true;

            return EditableProperties[index].IsReadOnly;
        }

        /// <summary>
        /// Pobiera etykietę właściwości
        /// </summary>
        public string GetPropertyLabel(int index)
        {
            if (EditableProperties == null || index < 0 || index >= EditableProperties.Count)
                return "";

            return EditableProperties[index].Label;
        }
        public bool UpdateEditableProperty(int index, double value)
        {
            if (EditableProperties == null ||
                index < 0 ||
                index >= EditableProperties.Count)
            {
                return false;
            }

            value = Math.Round(value, 4); // Zaokrąglamy wartość do 4 miejsc po przecinku

            var prop = EditableProperties[index];

            if (prop == null)
                return false;

            double staraWartosc = prop.Value;

            bool zmianaWartosci =
                Math.Abs(staraWartosc - value) > 0.01;

            Console.WriteLine(
                $"[UpdateEditableProperty] START: " +
                $"Index={index}, Label='{prop.Label}', " +
                $"Stara={staraWartosc}, Nowa={value}, " +
                $"ZmianaWartosci={zmianaWartosci}, " +
                $"GabarytOkna={prop.gabarytOkna}");

            // Aktualizacja wartości edytowanej właściwości.
            prop.Value = value;

            // Propagacja ruchu linii, jeśli to nie jest gabaryt okna.
            if (zmianaWartosci &&
                !prop.gabarytOkna &&
                prop.ShapeId != null)
            {
                PropagujRuchLinii(prop, staraWartosc, value);
            }

            bool jestZmianaGabarytow = false;

            if (prop.gabarytOkna && !string.IsNullOrWhiteSpace(prop.Label))
            {
                string label = prop.Label.Trim().ToLowerInvariant();

                if (label.StartsWith("szerokość"))
                {
                    jestZmianaGabarytow =
                        Math.Abs(Szerokosc - value) > 0.01;

                    Szerokosc = value;
                }
                else if (label.StartsWith("wysokość bok lewy"))
                {
                    // Zmieniamy wyłącznie lewy bok.
                    jestZmianaGabarytow =
                        Math.Abs(HeightLeft - value) > 0.01;

                    HeightLeft = value;
                }
                else if (label.StartsWith("wysokość bok prawy"))
                {
                    // Zmieniamy wyłącznie prawy bok.
                    jestZmianaGabarytow =
                        Math.Abs(HeightRight - value) > 0.01;

                    HeightRight = value;
                }
                else if (label.StartsWith("wysokość"))
                {
                    // Wysokość całkowita okna.
                    jestZmianaGabarytow =
                        Math.Abs(Wysokosc - value) > 0.01;

                    Wysokosc = value;
                }
                else if (label.StartsWith("promień okna"))
                {
                    double nowyWymiar = value * 2.0;

                    jestZmianaGabarytow =
                        Math.Abs(Szerokosc - nowyWymiar) > 0.01 ||
                        Math.Abs(Wysokosc - nowyWymiar) > 0.01;

                    Szerokosc = nowyWymiar;
                    Wysokosc = nowyWymiar;
                }
                else if (label.StartsWith("wymiar okna kwadratowego"))
                {
                    jestZmianaGabarytow =
                        Math.Abs(Szerokosc - value) > 0.01 ||
                        Math.Abs(Wysokosc - value) > 0.01;

                    Szerokosc = value;
                    Wysokosc = value;
                }
            }

            Console.WriteLine(
                $"[UpdateEditableProperty] KONIEC: " +
                $"Szerokosc={Szerokosc}, Wysokosc={Wysokosc}, " +
                $"JestZmianaGabarytow={jestZmianaGabarytow}");

            return jestZmianaGabarytow;
        }

        /// <summary>
        /// Po zmianie właściwości linii (X1, X2, Y1, Y2) – przesuwa końce innych linii,
        /// które miały koniec w starym punkcie.
        /// </summary>
        /// <summary>
        /// Po edycji X1/X2/Y1/Y2 linii – przesuwa końce innych linii, które leżały
        /// NA starej pozycji edytowanej linii (na jej osi i w zakresie).
        /// </summary>
        /// <summary>
        /// Propaguje ruch linii:
        /// - Zmiana X pionowej → NIC nie propaguj (pionowe X są niezależne)
        /// - Zmiana Y poziomej → przesuń końce pionowych stycznych (Y1/Y2 tych pionowych)
        /// - Zmiana X poziomej → NIC
        /// - Zmiana Y pionowej → NIC (użytkownik sam decyduje)
        /// </summary>
        private void PropagujRuchLinii(
            EditableProperty zmienionaProp,
            double staraWartosc,
            double nowaWartosc,
            double tolerancja = 1.0)
        {
            var label = zmienionaProp.Label?.ToLower() ?? "";

            bool toX1 = label.StartsWith("x1") || label.Contains("w osi x1");
            bool toX2 = label.StartsWith("x2") || label.Contains("w osi x2");
            bool toY1 = label.StartsWith("y1") || label.Contains("w osi y1");
            bool toY2 = label.StartsWith("y2") || label.Contains("w osi y2");

            if (!toX1 && !toX2 && !toY1 && !toY2) return;

            bool zmianaX = (toX1 || toX2);
            bool zmianaY = (toY1 || toY2);

            bool liniaPozioma = zmienionaProp.IsPozioma;
            bool liniaPionowa = zmienionaProp.IsPionowa;

            // ═══════════════════════════════════════════════════════════
            // REGUŁA 1: Zmiana X pionowej → NIC nie propaguj
            // ═══════════════════════════════════════════════════════════
            if (liniaPionowa && zmianaX)
            {
                Console.WriteLine(
                    $"🔗 PropagujRuchLinii: PIONOWA zmiana X ({staraWartosc:F1}→{nowaWartosc:F1}) " +
                    $"— brak propagacji (pionowe X są niezależne)");
                return;
            }

            // ═══════════════════════════════════════════════════════════
            // REGUŁA 2: Zmiana Y pionowej → NIC nie propaguj
            //           (użytkownik ręcznie ustawia koniec pionowej)
            // ═══════════════════════════════════════════════════════════
            if (liniaPionowa && zmianaY)
            {
                Console.WriteLine(
                    $"🔗 PropagujRuchLinii: PIONOWA zmiana Y ({staraWartosc:F1}→{nowaWartosc:F1}) " +
                    $"— brak propagacji (ręczna edycja końca pionowej)");
                return;
            }

            // ═══════════════════════════════════════════════════════════
            // REGUŁA 3: Zmiana X poziomej → NIC nie propaguj (rzadkie)
            // ═══════════════════════════════════════════════════════════
            if (liniaPozioma && zmianaX)
            {
                Console.WriteLine(
                    $"🔗 PropagujRuchLinii: POZIOMA zmiana X ({staraWartosc:F1}→{nowaWartosc:F1}) " +
                    $"— brak propagacji");
                return;
            }

            // ═══════════════════════════════════════════════════════════
            // REGUŁA 4: Zmiana Y poziomej → przesuń końce pionowych stycznych
            // ═══════════════════════════════════════════════════════════
            if (liniaPozioma && zmianaY)
            {
                // Zakres X poziomej — w nim szukamy pionowych stycznych
                var x1Prop = EditableProperties.FirstOrDefault(p =>
                    p.ShapeId == zmienionaProp.ShapeId && (p.Label?.ToLower().StartsWith("x1") == true));
                var x2Prop = EditableProperties.FirstOrDefault(p =>
                    p.ShapeId == zmienionaProp.ShapeId && (p.Label?.ToLower().StartsWith("x2") == true));

                double lineX1 = x1Prop?.Value ?? 0;
                double lineX2 = x2Prop?.Value ?? 0;
                double minZakres = Math.Min(lineX1, lineX2) - tolerancja;
                double maxZakres = Math.Max(lineX1, lineX2) + tolerancja;

                Console.WriteLine(
                    $"🔗 PropagujRuchLinii: POZIOMA zmiana Y {staraWartosc:F1}→{nowaWartosc:F1}, " +
                    $"zakres X: [{minZakres:F1}..{maxZakres:F1}]");

                int propagowane = 0;

                for (int i = 0; i < EditableProperties.Count; i++)
                {
                    var other = EditableProperties[i];

                    if (other.ShapeId == zmienionaProp.ShapeId) continue;
                    if (other.gabarytOkna) continue;
                    if (!other.IsPionowa) continue;   // ⭐ TYLKO pionowe

                    if (string.IsNullOrEmpty(other.NazwaObiektu) ||
                        !other.NazwaObiektu.ToLower().Contains("linia"))
                        continue;

                    var otherLabel = other.Label?.ToLower() ?? "";
                    bool otherIsX1 = otherLabel.StartsWith("x1") || otherLabel.Contains("w osi x1");
                    bool otherIsX2 = otherLabel.StartsWith("x2") || otherLabel.Contains("w osi x2");
                    bool otherIsY1 = otherLabel.StartsWith("y1") || otherLabel.Contains("w osi y1");
                    bool otherIsY2 = otherLabel.StartsWith("y2") || otherLabel.Contains("w osi y2");

                    // Interesują nas tylko Y1/Y2 innych pionowych
                    if (!otherIsY1 && !otherIsY2) continue;

                    // ⭐ Sprawdź czy ten koniec pionowej DOTYKA starej pozycji poziomej
                    if (Math.Abs(other.Value - staraWartosc) >= tolerancja) continue;

                    // ⭐ Sprawdź czy X pionowej jest w zakresie X poziomej
                    string xParaLabel = otherIsY1 ? "x1" : "x2";
                    var otherXPara = EditableProperties.FirstOrDefault(p =>
                        p.ShapeId == other.ShapeId &&
                        (p.Label?.ToLower().StartsWith(xParaLabel) == true ||
                         p.Label?.ToLower().Contains($"w osi {xParaLabel}") == true));

                    if (otherXPara == null) continue;

                    double otherX = otherXPara.Value;

                    if (otherX < minZakres || otherX > maxZakres) continue;

                    // ⭐ Propaguj — zmień Y tego końca pionowej
                    other.SetValue(nowaWartosc);
                    propagowane++;

                    Console.WriteLine(
                        $"   ✅ Y: '{other.Label}' (ShapeId={other.ShapeId?.Substring(0, 8)}) " +
                        $"X={otherX:F1} — koniec pionowej stycznej → Y={nowaWartosc:F1}");
                }

                Console.WriteLine($"   🔗 propagowano {propagowane} właściwości");
            }
        }

        /// <summary>
        /// Znajduje i aktualizuje właściwość po nazwie (Label)
        /// </summary>
        public void UpdateEditableProperty(string label, double value)
        {
            var index = EditableProperties?.FindIndex(p => p.Label == label) ?? -1;
            if (index >= 0)
            {
                UpdateEditableProperty(index, value);
            }
        }

        public ConstWlasciwosciOkna DeepCopy()
        {
            return new ConstWlasciwosciOkna
            {
                IdZmiany = IdZmiany,

                Wierzcholki = Wierzcholki?
                    .Select(p => new XPoint(p.X, p.Y)).ToList(),

                WierzcholkiWartosciNominalne = WierzcholkiWartosciNominalne?
                    .Select(p => new XPoint(p.X, p.Y)).ToList(),

                WierzcholkiInner = WierzcholkiInner?
                    .Select(p => new XPoint(p.X, p.Y)).ToList(),

                Kontur = Kontur?.ToList() ?? new(),
                KonturInner = KonturInner?.ToList() ?? new(),
                KonturSzyby = KonturSzyby?.ToList(),
                KonturOkucia = KonturOkucia?.ToList(),

                MVCKonfModelu = MVCKonfModelu,
                WybranyModel = WybranyModel,

                ListaKwadratow = ListaKwadratow?
                    .ToList(),

                Szerokosc = Szerokosc,
                Wysokosc = Wysokosc,
                HeightLeft = HeightLeft,
                HeightRight = HeightRight,

                EditableProperties = EditableProperties?
                    .Select(p => p.DeepCopy())
                    .ToList() ?? new(),

                KolorZewnetrzny = KolorZewnetrzny,
                KolorWewnetrzny = KolorWewnetrzny,
                GuidKolorZewnetrzny = GuidKolorZewnetrzny,
                GuidKolorWewnetrzny = GuidKolorWewnetrzny,

                KolorUszczelkiSzyby = KolorUszczelkiSzyby,
                TypSzyby = TypSzyby,
                GruboscPakietu = GruboscPakietu,
                WspolczynnikPrzepuszczalnosciCieplaSzyby =
                    WspolczynnikPrzepuszczalnosciCieplaSzyby,
                WspolczynnikPrzepuszczalnosciCieplaOkna =
                    WspolczynnikPrzepuszczalnosciCieplaOkna,

                TypKlamki = TypKlamki,
                TypUszczelek = TypUszczelek,
                TypOslonPrzeciwsłonecznych = TypOslonPrzeciwsłonecznych,
                TypMontazu = TypMontazu,

                Komunikaty = Komunikaty
            };
        }

    }
}