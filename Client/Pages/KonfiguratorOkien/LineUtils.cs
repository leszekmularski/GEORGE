using GEORGE.Client.Pages.Models;
using GEORGE.Client.Pages.Wyroby;
using GEORGE.Shared.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace GEORGE.Client.Pages.KonfiguratorOkien
{

    public static class LineUtils
    {

        // Domyślnie "nic nie loguje" – nadpisywany przy starcie
        private static ILogger _logger = NullLogger.Instance;

        // Wywoływane raz przy starcie aplikacji
        public static void Initialize(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger("GEORGE.Client.Pages.KonfiguratorOkien.LineUtils");
        }

        private const double Tolerance = 0.001;
        private const double MoveTolerance = 0.5;

        // =====================================================================
        // USUWANIE LINII POZA KSZTAŁTAMI
        // =====================================================================

        public static async Task RemoveLinesOutsideShapes(List<IShapeDC> shapes)
        {
            var closedShapes = shapes.Where(s => s is not XLineShape).ToList();
            var lines = shapes.OfType<XLineShape>().ToList();

            foreach (var line in lines)
            {
                bool intersectsAny = closedShapes.Any(s =>
                {
                    var bbox = s.GetBoundingBox();

                    // Szybki test bbox
                    if (!LineIntersectsBoundingBox(line, bbox))
                        return false;

                    // Test rzeczywistych krawędzi
                    var edges = PobierzKrawedzieKsztaltu(s, bbox);

                    foreach (var (start, end) in edges)
                    {
                        if (FindIntersection(start.X, start.Y, end.X, end.Y,
                                             line.X1, line.Y1, line.X2, line.Y2,
                                             out _, out _))
                            return true;
                    }

                    // Sprawdź, czy któryś koniec linii leży wewnątrz kształtu
                    return IsPointInsideShape(line.X1, line.Y1, s, edges)
                        || IsPointInsideShape(line.X2, line.Y2, s, edges);
                });

                if (!intersectsAny)
                    shapes.Remove(line);
            }

            await Task.CompletedTask;
        }

        /// <summary>
        /// Zwraca listę krawędzi (odcinków) kształtu.
        /// Dla prostokątów i kwadratów używa bbox, dla pozostałych – rzeczywiste krawędzie.
        /// </summary>
        private static List<(XPoint Start, XPoint End)> PobierzKrawedzieKsztaltu(
            IShapeDC shape, BoundingBox bbox)
        {
            return shape switch
            {
                XCircleShape c => GetCircleEdges(c, segments: 64),
                XTriangleShape t => t.GetEdges(),
                XTrapezoidShape trap => trap.GetEdges(),
                XHouseShape h => h.GetEdges(),
                XRoundedTopRectangleShape r => r.GetEdges(),
                XRoundedTopRectangleShapeFixed rf => rf.GetEdges(),
                XRoundedRectangleShape rr => rr.GetEdges(),
                _ => GetBoundingBoxEdges(bbox)
            };
        }

        private static List<(XPoint Start, XPoint End)> GetCircleEdges(
        XCircleShape circle, int segments)
        {
            var edges = new List<(XPoint, XPoint)>();
            double cx = circle.X;
            double cy = circle.Y;
            double r = circle.Radius;
            double step = 2 * Math.PI / segments;

            XPoint prev = new XPoint(cx + r, cy);

            for (int i = 1; i <= segments; i++)
            {
                double angle = i * step;
                XPoint next = new XPoint(cx + r * Math.Cos(angle), cy + r * Math.Sin(angle));
                edges.Add((prev, next));
                prev = next;
            }

            return edges;
        }

        private static List<(XPoint Start, XPoint End)> GetBoundingBoxEdges(BoundingBox bbox)
        {
            var p1 = new XPoint(bbox.X, bbox.Y);
            var p2 = new XPoint(bbox.X + bbox.Width, bbox.Y);
            var p3 = new XPoint(bbox.X + bbox.Width, bbox.Y + bbox.Height);
            var p4 = new XPoint(bbox.X, bbox.Y + bbox.Height);

            return new List<(XPoint, XPoint)>
            {
                (p1, p2), (p2, p3), (p3, p4), (p4, p1)
            };
        }

        private static bool IsPointInsideShape(
            double x, double y, IShapeDC shape, List<(XPoint Start, XPoint End)> edges)
        {
            // Test promienia na krawędziach
            return IsPointInsidePolygon(
                x, y,
                edges.SelectMany(e => new[] { e.Start, e.End }).Distinct().ToList());
        }

        // =====================================================================
        // WYDŁUŻANIE LINII DO KSZTAŁTÓW
        // =====================================================================

        public static async Task ExtendLinesToShapes(List<IShapeDC> shapes, double scaleFactor)
        {
            var closedShapes = shapes.Where(s => s is not XLineShape).ToList();
            var lines = shapes.OfType<XLineShape>().ToList();

            foreach (var lineGroup in GroupRelatedLines(lines))
            {
                // ⭐ Grupa NIEKOLINIOWA – użytkownik zmienił położenie jednej linii w grupie.
                //    Nie traktuj grupy jako całości – rozciągnij każdą linię OSOBNO.
                if (lineGroup.Count > 1 && !CzyGrupaJestKoliniowa(lineGroup))
                {
                    _logger.LogDebug($"⚠️ ExtendLinesToShapes: grupa {lineGroup.First().SplitGroupId} NIEKOLINIOWA " +
                                      $"(użytkownik zmienił położenie) – traktuję każdą linię osobno");

                    foreach (var line in lineGroup)
                    {
                        _logger.LogDebug($"   Line {line.ID?.Substring(0, 8)}: " +
                                          $"({line.X1:F1},{line.Y1:F1}) → ({line.X2:F1},{line.Y2:F1})");

                        foreach (var shape in closedShapes)
                        {
                            var bbox = shape.GetBoundingBox();
                            var extended = await ExtendLineToBoundingBox(line, bbox, scaleFactor);
                            SetLineEndpoints(line, extended.X1, extended.Y1, extended.X2, extended.Y2);
                        }
                    }

                    continue;
                }

                // Grupa koliniowa – traktuj jako jedną podzieloną linię
                foreach (var shape in closedShapes)
                {
                    var bbox = shape.GetBoundingBox();

                    if (lineGroup.Count == 1)
                    {
                        var line = lineGroup[0];
                        var extended = await ExtendLineToBoundingBox(line, bbox, scaleFactor);
                        SetLineEndpoints(line, extended.X1, extended.Y1, extended.X2, extended.Y2);
                    }
                    else
                    {
                        var envelope = CreateGroupEnvelope(lineGroup);
                        var extended = await ExtendLineToBoundingBox(envelope, bbox, scaleFactor);
                        SetGroupOuterEndpoints(lineGroup, extended.X1, extended.Y1, extended.X2, extended.Y2);
                    }
                }
            }

            await Task.CompletedTask;
        }

        /// <summary>
        /// Sprawdza, czy linie w grupie leżą na tej samej osi (pion lub poziom).
        /// Jeśli tak – można je traktować jako jedną linię i tworzyć wspólną envelope.
        /// Jeśli nie – użytkownik zmienił ręcznie położenie jednej z nich i grupy nie wolno łączyć.
        /// </summary>
        private static bool CzyGrupaJestKoliniowa(IReadOnlyCollection<XLineShape> lineGroup)
        {
            if (lineGroup.Count <= 1) return true;

            var first = lineGroup.First();

            bool firstVertical = Math.Abs(first.X2 - first.X1) < Tolerance;
            bool firstHorizontal = Math.Abs(first.Y2 - first.Y1) < Tolerance;

            if (!firstVertical && !firstHorizontal)
            {
                // Pierwsza linia skośna – grupa „koliniowa”, jeśli wszystkie są tą samą skośną
                foreach (var line in lineGroup.Skip(1))
                {
                    double dx1 = first.X2 - first.X1, dy1 = first.Y2 - first.Y1;
                    double dx2 = line.X2 - line.X1, dy2 = line.Y2 - line.Y1;

                    // Sprawdź równoległość (iloczyn wektorowy = 0)
                    double cross = dx1 * dy2 - dy1 * dx2;
                    if (Math.Abs(cross) > 0.5) return false;

                    // Sprawdź, czy leżą na tej samej prostej
                    double cross2 = dx1 * (line.Y1 - first.Y1) - dy1 * (line.X1 - first.X1);
                    if (Math.Abs(cross2) > 0.5) return false;
                }
                return true;
            }

            if (firstVertical)
            {
                // Wszystkie muszą mieć to samo X
                foreach (var line in lineGroup.Skip(1))
                {
                    if (Math.Abs(line.X1 - first.X1) > 0.5) return false;
                    if (Math.Abs(line.X2 - first.X2) > 0.5) return false;
                }
                return true;
            }

            // Poziome
            foreach (var line in lineGroup.Skip(1))
            {
                if (Math.Abs(line.Y1 - first.Y1) > 0.5) return false;
                if (Math.Abs(line.Y2 - first.Y2) > 0.5) return false;
            }
            return true;
        }

        /// <summary>
        /// Wydłuża linię do krawędzi bounding boxa.
        /// ⭐ Poprawka: przekazuje WSZYSTKIE flagi linii (w tym IsSkosna).
        /// </summary>
        public static async Task<XLineShape> ExtendLineToBoundingBox(
           XLineShape line,
           BoundingBox bbox,
           double scaleFactor)
        {
            double x1 = line.X1;
            double y1 = line.Y1;
            double x2 = line.X2;
            double y2 = line.Y2;

            double dx = x2 - x1;
            double dy = y2 - y1;

            XLineShape result;

            // ============================================================
            // PIONOWA
            // ============================================================
            // X MUSI POZOSTAĆ STAŁY.
            // Wydłużamy wyłącznie Y.
            // ============================================================
            if (Math.Abs(dx) < Tolerance)
            {
                double fixedX = (x1 + x2) / 2.0;

                result = new XLineShape(
                    fixedX,
                    bbox.Y,
                    fixedX,
                    bbox.Y + bbox.Height,
                    scaleFactor,
                    line.NazwaObj,
                    line.RuchomySlupek,
                    line.PionPoziom,
                    line.DualRama,
                    line.GenerowaneZRamy,
                    line.StalySlupek,
                    line.IsSkosna)
                {
                    ID = line.ID,
                    SplitGroupId = line.SplitGroupId
                };

                await Task.CompletedTask;
                return result;
            }

            // ============================================================
            // POZIOMA
            // ============================================================
            // Y MUSI POZOSTAĆ STAŁY.
            // Wydłużamy wyłącznie X.
            // ============================================================
            if (Math.Abs(dy) < Tolerance)
            {
                double fixedY = (y1 + y2) / 2.0;

                result = new XLineShape(
                    bbox.X,
                    fixedY,
                    bbox.X + bbox.Width,
                    fixedY,
                    scaleFactor,
                    line.NazwaObj,
                    line.RuchomySlupek,
                    line.PionPoziom,
                    line.DualRama,
                    line.GenerowaneZRamy,
                    line.StalySlupek,
                    line.IsSkosna)
                {
                    ID = line.ID,
                    SplitGroupId = line.SplitGroupId
                };

                await Task.CompletedTask;
                return result;
            }

            // ============================================================
            // SKOŚNA
            // ============================================================
            // Dla linii ukośnych pozostawiamy dotychczasowy mechanizm.
            // ============================================================

            double leftFactor = (bbox.X - x1) / dx;
            double rightFactor = ((bbox.X + bbox.Width) - x1) / dx;

            double topFactor = (bbox.Y - y1) / dy;
            double bottomFactor = ((bbox.Y + bbox.Height) - y1) / dy;

            double minFactor = Math.Min(
                leftFactor,
                Math.Min(
                    rightFactor,
                    Math.Min(topFactor, bottomFactor)));

            double maxFactor = Math.Max(
                leftFactor,
                Math.Max(
                    rightFactor,
                    Math.Max(topFactor, bottomFactor)));

            double newX1 = x1 + dx * minFactor;
            double newY1 = y1 + dy * minFactor;

            double newX2 = x1 + dx * maxFactor;
            double newY2 = y1 + dy * maxFactor;

            result = new XLineShape(
                newX1,
                newY1,
                newX2,
                newY2,
                scaleFactor,
                line.NazwaObj,
                line.RuchomySlupek,
                line.PionPoziom,
                line.DualRama,
                line.GenerowaneZRamy,
                line.StalySlupek,
                line.IsSkosna)
            {
                ID = line.ID,
                SplitGroupId = line.SplitGroupId
            };

            await Task.CompletedTask;
            return result;
        }


        // =====================================================================
        // PRZYCINANIE LINII DO BBOX (prawdziwe skracanie)
        // =====================================================================

        /// <summary>
        /// ⭐ Poprawka: prawdziwe przycinanie linii do bboxa.
        /// Jeśli linia wystaje poza bbox – obcina do krawędzi.
        /// Jeśli linia jest w środku – zostawia bez zmian.
        /// </summary>
        public static async Task ShortenLineToBoundingBox(
            XLineShape line, BoundingBox bbox, double _scaleFactor)
        {
            var intersections = new List<XPoint>();

            CheckEdgeIntersection(bbox.X, bbox.Y, bbox.X + bbox.Width, bbox.Y, line, intersections);
            CheckEdgeIntersection(bbox.X + bbox.Width, bbox.Y, bbox.X + bbox.Width, bbox.Y + bbox.Height, line, intersections);
            CheckEdgeIntersection(bbox.X, bbox.Y + bbox.Height, bbox.X + bbox.Width, bbox.Y + bbox.Height, line, intersections);
            CheckEdgeIntersection(bbox.X, bbox.Y, bbox.X, bbox.Y + bbox.Height, line, intersections);

            intersections = intersections
                .Distinct()
                .OrderBy(p => Distance(line.X1, line.Y1, p.X, p.Y))
                .ToList();

            if (intersections.Count == 2)
            {
                line.X1 = intersections[0].X;
                line.Y1 = intersections[0].Y;
                line.X2 = intersections[1].X;
                line.Y2 = intersections[1].Y;
            }
            else if (intersections.Count == 1)
            {
                bool startWewnatrz = bbox.Contains(line.X1, line.Y1);
                bool endWewnatrz = bbox.Contains(line.X2, line.Y2);

                if (startWewnatrz && !endWewnatrz)
                {
                    line.X2 = intersections[0].X;
                    line.Y2 = intersections[0].Y;
                }
                else if (!startWewnatrz && endWewnatrz)
                {
                    line.X1 = intersections[0].X;
                    line.Y1 = intersections[0].Y;
                }
            }
            // 0 przecięć: linia w całości wewnątrz lub w całości zewnątrz – bez zmian

            await Task.CompletedTask;
        }

        // =====================================================================
        // PRZYCINANIE LINII DO WSZYSTKICH ZAMKNIĘTYCH KSZTAŁTÓW
        // =====================================================================
        public static async Task ShortenLinesInsideShapes(List<IShapeDC> shapes, double _scaleFactor)
        {
            var closedShapes = shapes.Where(s => s is not XLineShape).ToList();
            var lines = shapes.OfType<XLineShape>().ToList();

            foreach (var lineGroup in GroupRelatedLines(lines))
            {
                // ⭐ Grupa NIEKOLINIOWA – traktuj każdą linię osobno
                if (lineGroup.Count > 1 && !CzyGrupaJestKoliniowa(lineGroup))
                {
                    _logger.LogDebug($"⚠️ ShortenLinesInsideShapes: grupa {lineGroup.First().SplitGroupId} NIEKOLINIOWA – traktuję osobno");

                    foreach (var line in lineGroup)
                    {
                        foreach (var shape in closedShapes)
                        {
                            await ShortenLineInsideShapeForBoundary(line, shape, _scaleFactor);
                        }
                    }
                    continue;
                }

                // Grupa koliniowa – traktuj jako jedną linię
                foreach (var shape in closedShapes)
                {
                    if (lineGroup.Count == 1)
                    {
                        await ShortenLineInsideShapeForBoundary(lineGroup[0], shape, _scaleFactor);
                    }
                    else
                    {
                        var envelope = CreateGroupEnvelope(lineGroup);
                        await ShortenLineInsideShapeForBoundary(envelope, shape, _scaleFactor);
                        SetGroupOuterEndpoints(lineGroup, envelope.X1, envelope.Y1, envelope.X2, envelope.Y2);
                    }
                }
            }

            await Task.CompletedTask;
        }

        private static async Task ShortenLineInsideShapeForBoundary(
        XLineShape line, IShapeDC shape, double scaleFactor)
        {
            switch (shape)
            {
                case XCircleShape circle:
                    // ⭐ NIE przycinaj do bbox – okrąg to nie kwadrat!
                    //    Użyj okręgu z pełnym zakresem t (rozciąga lub przycina)
                    await ExtendOrShortenLineToCircle(line,
                        new XPoint(circle.X, circle.Y),
                        circle.Radius);
                    break;

                case XTriangleShape triangle:
                    await ShortenLineToBoundingBox(line, shape.GetBoundingBox(), scaleFactor);
                    await ShortenLineInsidePolygon(line, triangle.GetVertices());
                    break;

                case XHouseShape house:
                    await ShortenLineToBoundingBox(line, shape.GetBoundingBox(), scaleFactor);
                    await ShortenLineToShape(line, house.GetEdges());
                    break;

                case XRoundedTopRectangleShape rounded:
                    await ExtendOrShortenLineToCircle(line,
                        new XPoint(rounded.X + rounded.Width / 2, rounded.Y + rounded.Radius),
                        rounded.Radius,
                        arcBaseY: rounded.Y + rounded.Radius);
                    await ShortenLineToBoundingBox(line, shape.GetBoundingBox(), scaleFactor);
                    break;

                case XRoundedTopRectangleShapeFixed roundedf:
                    await ExtendOrShortenLineToCircle(line,
                        new XPoint(roundedf.X + roundedf.Width / 2, roundedf.Y + roundedf.Radius),
                        roundedf.Radius,
                        arcBaseY: roundedf.Y + roundedf.ArcHeight);
                    await ShortenLineToBoundingBox(line, shape.GetBoundingBox(), scaleFactor);
                    break;

                case XRoundedRectangleShape roundedRect:
                    await ExtendOrShortenLineToCircle(line,
                        new XPoint(roundedRect.X + roundedRect.Width / 2, roundedRect.Y + roundedRect.Radius),
                        roundedRect.Radius,
                        arcBaseY: roundedRect.Y + roundedRect.Radius);
                    await ShortenLineToBoundingBox(line, shape.GetBoundingBox(), scaleFactor);
                    break;

                case XTrapezoidShape trap:
                    await ShortenLineToBoundingBox(line, shape.GetBoundingBox(), scaleFactor);
                    await ShortenLineToShape(line, trap.GetEdges());
                    break;

                default:
                    await ShortenLineToBoundingBox(line, shape.GetBoundingBox(), scaleFactor);
                    break;
            }
        }

        // =====================================================================
        // ROZMIESZCZANIE LINII
        // =====================================================================
        public static async Task DistributeLines(
        List<IShapeDC> shapes,
        bool recznaZmiana,
        bool wymusWysrodkowanie = false)
        {
            if (recznaZmiana) return;

            var lines = shapes.OfType<XLineShape>().ToList();
            if (lines.Count == 0) return;

            var closedShapes = shapes.Where(s => s is not XLineShape).ToList();
            if (closedShapes.Count == 0) return;

            double minX = closedShapes.Min(s => s.GetBoundingBox().Left);
            double maxX = closedShapes.Max(s => s.GetBoundingBox().Right);
            double minY = closedShapes.Min(s => s.GetBoundingBox().Top);
            double maxY = closedShapes.Max(s => s.GetBoundingBox().Bottom);

            // ⭐ Sprawdź, czy linie są już rozmieszczone
            //    (pomijane, gdy wymusWysrodkowanie == true)
            if (!wymusWysrodkowanie)
            {
                bool wszystkieWDomyslnychPozycjach = lines.All(l =>
                    l.X1 < minX - 1 || l.X1 > maxX + 1 ||
                    l.Y1 < minY - 1 || l.Y1 > maxY + 1);

                if (!wszystkieWDomyslnychPozycjach)
                {
                    _logger.LogDebug("⏭️ DistributeLines: linie już są rozmieszczone, pomijam");
                    return;
                }
            }
            else
            {
                _logger.LogDebug("📏 DistributeLines: WYMUSZAM wyśrodkowanie");
            }

            // === Grupowanie linii ===
            var verticalLineGroups = GroupLinesForDistribution(
                lines.Where(l => Math.Abs(l.X1 - l.X2) < Tolerance),
                line => line.X1);

            var horizontalLineGroups = GroupLinesForDistribution(
                lines.Where(l => Math.Abs(l.Y1 - l.Y2) < Tolerance),
                line => line.Y1);
            // Zachowujemy pierwotną kolejność linii z kolekcji shapes.


            const double MinOffsetFromAxis = 1.0;

            // ============================================================
            // PIONOWE
            // ============================================================
            if (verticalLineGroups.Any())
            {
                if (verticalLineGroups.Count == 1)
                {
                    // Jedna linia pionowa → środek X
                    var group = verticalLineGroups.First();
                    double oldX = group[0].X1;
                    double newX = (minX + maxX) / 2.0;

                    SetVerticalGroupPosition(group, newX);
                    MoveAttachedPoints(lines, oldX, newX, isVertical: true);

                    _logger.LogDebug($"   📏 Pion: {oldX:F3} → {newX:F3} (środek)");
                }
                else
                {
                    // Wiele linii pionowych → równomierne rozłożenie
                    double spacing = (maxX - minX) / (verticalLineGroups.Count + 1);
                    int i = 1;

                    foreach (var lineGroup in verticalLineGroups)
                    {
                        double x = minX + i * spacing;
                        if (Math.Abs(x) < Tolerance) x = MinOffsetFromAxis;

                        double oldX = lineGroup[0].X1;
                        SetVerticalGroupPosition(lineGroup, x);
                        MoveAttachedPoints(lines, oldX, x, isVertical: true);

                        _logger.LogDebug($"   📏 Pion [{i}]: {oldX:F3} → {x:F3}");
                        i++;
                    }
                }
            }

            // ============================================================
            // POZIOME
            // ============================================================
            if (horizontalLineGroups.Any())
            {
                if (horizontalLineGroups.Count == 1)
                {
                    // Jedna linia pozioma → środek Y
                    var group = horizontalLineGroups.First();
                    double oldY = group[0].Y1;
                    double newY = (minY + maxY) / 2.0;

                    SetHorizontalGroupPosition(group, newY);
                    MoveAttachedPoints(lines, oldY, newY, isVertical: false);

                    _logger.LogDebug($"   📏 Poziom: {oldY:F3} → {newY:F3} (środek)");
                }
                else
                {
                    // Wiele linii poziomych → równomierne rozłożenie
                    double spacing = (maxY - minY) / (horizontalLineGroups.Count + 1);
                    int i = 1;

                    foreach (var lineGroup in horizontalLineGroups)
                    {
                        double y = minY + i * spacing;
                        double oldY = lineGroup[0].Y1;
                        SetHorizontalGroupPosition(lineGroup, y);
                        MoveAttachedPoints(lines, oldY, y, isVertical: false);

                        _logger.LogDebug($"   📏 Poziom [{i}]: {oldY:F3} → {y:F3}");
                        i++;
                    }
                }
            }

            await Task.CompletedTask;
        }

        private static void MoveAttachedPoints(
            List<XLineShape> allLines,
            double oldCoord,
            double newCoord,
            bool isVertical,
            double tolerance = MoveTolerance)
        {
            if (Math.Abs(oldCoord - newCoord) < 0.001) return;

            foreach (var line in allLines)
            {
                if (isVertical)
                {
                    if (Math.Abs(line.X1 - oldCoord) <= tolerance) line.X1 = newCoord;
                    if (Math.Abs(line.X2 - oldCoord) <= tolerance) line.X2 = newCoord;
                }
                else
                {
                    if (Math.Abs(line.Y1 - oldCoord) <= tolerance) line.Y1 = newCoord;
                    if (Math.Abs(line.Y2 - oldCoord) <= tolerance) line.Y2 = newCoord;
                }
            }
        }

        private static List<List<XLineShape>> GroupLinesForDistribution(
            IEnumerable<XLineShape> lines,
            Func<XLineShape, double> coordinate)
        {
            return GroupRelatedLines(lines)
                .OrderBy(group => group.Average(coordinate))
                .ToList();
        }

        private static List<List<XLineShape>> GroupRelatedLines(IEnumerable<XLineShape> lines)
        {
            var grupy = lines
                .GroupBy(line => line.SplitGroupId ?? line.ID)
                .Select(group => group.ToList())
                .ToList();

            _logger.LogDebug($"🔍 GroupRelatedLines: {lines.Count()} linii → {grupy.Count} grup");
            foreach (var g in grupy)
            {
                _logger.LogDebug($"   Grupa {(g.First().SplitGroupId ?? g.First().ID)?.Substring(0, 8) ?? "null"}: {g.Count} linii");
                foreach (var l in g)
                {
                    _logger.LogDebug($"      Line {l.ID?.Substring(0, 8)}: " +
                                      $"({l.X1:F1},{l.Y1:F1}) → ({l.X2:F1},{l.Y2:F1})");
                }
            }

            return grupy;
        }

        // =====================================================================
        // ENVELOPE DLA GRUP LINII
        // =====================================================================

        /// <summary>
        /// ⭐ Poprawka: envelope dostaje unikalne ID i czyści SplitGroupId.
        /// </summary>
        private static XLineShape CreateGroupEnvelope(IReadOnlyCollection<XLineShape> lineGroup)
        {
            var (start, end) = GetGroupOuterEndpoints(lineGroup);
            var envelope = (XLineShape)lineGroup.First().Clone();

            SetLineEndpoints(envelope, start.X, start.Y, end.X, end.Y);

            // ⭐ Envelope to twór tymczasowy – unikalne ID, brak grupowania
            envelope.ID = Guid.NewGuid().ToString();
            envelope.SplitGroupId = null;

            return envelope;
        }


        private static void SetGroupOuterEndpoints(
        IReadOnlyCollection<XLineShape> lineGroup,
        double startX, double startY,
        double endX, double endY)
        {
            var (start, end) = GetGroupOuterEndpoints(lineGroup);
            SetEndpoint(start, startX, startY);
            SetEndpoint(end, endX, endY);

            // ⭐ Walidacja: po ustawieniu endpoints sprawdź, czy grupa nadal jest koliniowa
            if (!CzyGrupaJestKoliniowa(lineGroup))
            {
                _logger.LogDebug($"⚠️ SetGroupOuterEndpoints: grupa NIEKOLINIOWA po ustawieniu! " +
                                  $"SplitGroupId = {lineGroup.First().SplitGroupId}");

                foreach (var line in lineGroup)
                {
                    _logger.LogDebug($"   Line {line.ID?.Substring(0, 8)}: " +
                                      $"({line.X1:F1},{line.Y1:F1}) → ({line.X2:F1},{line.Y2:F1})");
                }
            }
        }

        /// <summary>
        /// ⭐ Poprawka: wymusza dodatni kierunek referencyjny.
        /// Zapobiega odwróceniu start/end przy ujemnym dx/dy.
        /// </summary>
        private static (LineEndpoint Start, LineEndpoint End) GetGroupOuterEndpoints(
            IReadOnlyCollection<XLineShape> lineGroup)
        {
            var reference = lineGroup
                .OrderByDescending(line => Math.Pow(line.X2 - line.X1, 2) + Math.Pow(line.Y2 - line.Y1, 2))
                .First();

            double deltaX = reference.X2 - reference.X1;
            double deltaY = reference.Y2 - reference.Y1;

            // ⭐ Wymuś dodatni kierunek
            if (deltaX < 0 || (Math.Abs(deltaX) < Tolerance && deltaY < 0))
            {
                deltaX = -deltaX;
                deltaY = -deltaY;
            }

            var endpoints = lineGroup.SelectMany(line => new[]
            {
                new LineEndpoint(line, true, line.X1, line.Y1),
                new LineEndpoint(line, false, line.X2, line.Y2)
            }).ToList();

            double Project(LineEndpoint endpoint) =>
                (endpoint.X - reference.X1) * deltaX + (endpoint.Y - reference.Y1) * deltaY;

            return (endpoints.OrderBy(Project).First(),
                    endpoints.OrderByDescending(Project).First());
        }

        private static void SetEndpoint(LineEndpoint endpoint, double x, double y)
        {
            if (endpoint.IsStart)
            {
                endpoint.Line.X1 = x;
                endpoint.Line.Y1 = y;
            }
            else
            {
                endpoint.Line.X2 = x;
                endpoint.Line.Y2 = y;
            }
        }

        private static void SetLineEndpoints(XLineShape line, double x1, double y1, double x2, double y2)
        {
            line.X1 = x1;
            line.Y1 = y1;
            line.X2 = x2;
            line.Y2 = y2;
        }

        private readonly record struct LineEndpoint(XLineShape Line, bool IsStart, double X, double Y);

        private static void SetVerticalGroupPosition(IEnumerable<XLineShape> lineGroup, double x)
        {
            foreach (var line in lineGroup)
                line.X1 = line.X2 = x;
        }

        private static void SetHorizontalGroupPosition(IEnumerable<XLineShape> lineGroup, double y)
        {
            foreach (var line in lineGroup)
                line.Y1 = line.Y2 = y;
        }

        // =====================================================================
        // PODSTAWOWE METODY GEOMETRYCZNE
        // =====================================================================

        public static void CheckEdgeIntersection(
            double x1, double y1, double x2, double y2,
            XLineShape line, List<XPoint> intersections)
        {
            if (FindIntersection(x1, y1, x2, y2, line.X1, line.Y1, line.X2, line.Y2,
                                 out double ix, out double iy))
            {
                intersections.Add(new XPoint(ix, iy));
            }
        }

        public static bool FindIntersection(
            double aX1, double aY1, double aX2, double aY2,
            double bX1, double bY1, double bX2, double bY2,
            out double x, out double y)
        {
            x = 0; y = 0;
            double d = (aX1 - aX2) * (bY1 - bY2) - (aY1 - aY2) * (bX1 - bX2);
            if (Math.Abs(d) < Tolerance) return false;

            double t = ((aX1 - bX1) * (bY1 - bY2) - (aY1 - bY1) * (bX1 - bX2)) / d;
            double u = -((aX1 - aX2) * (aY1 - bY1) - (aY1 - aY2) * (aX1 - bX1)) / d;

            if (t < 0 || t > 1 || u < 0 || u > 1) return false;

            x = aX1 + t * (aX2 - aX1);
            y = aY1 + t * (aY2 - aY1);
            return true;
        }

        public static double Distance(double x1, double y1, double x2, double y2)
        {
            return Math.Sqrt(Math.Pow(x2 - x1, 2) + Math.Pow(y2 - y1, 2));
        }

        public static bool LineIntersectsBoundingBox(XLineShape line, BoundingBox bbox)
        {
            return !(line.X2 < bbox.X || line.X1 > bbox.X + bbox.Width ||
                     line.Y2 < bbox.Y || line.Y1 > bbox.Y + bbox.Height);
        }

        // =====================================================================
        // PRZYCINANIE DO OKRĘGU / POLYGONU / KRAWĘDZI
        // =====================================================================

        public static async Task ShortenLineInsideCircle(XLineShape line, XCircleShape circle)
        {
            var intersections = new List<XPoint>();
            FindCircleIntersections(circle, line, ref intersections);

            if (intersections.Count == 2)
            {
                line.X1 = intersections[0].X;
                line.Y1 = intersections[0].Y;
                line.X2 = intersections[1].X;
                line.Y2 = intersections[1].Y;
            }
            else if (intersections.Count == 1)
            {
                if (IsPointInsideCircle(line.X1, line.Y1, circle))
                {
                    line.X2 = intersections[0].X;
                    line.Y2 = intersections[0].Y;
                }
                else
                {
                    line.X1 = intersections[0].X;
                    line.Y1 = intersections[0].Y;
                }
            }

            await Task.CompletedTask;
        }

        public static async Task ShortenLineInsidePolygon(XLineShape line, List<XPoint> polygonVertices)
        {
            var intersections = new List<XPoint>();

            int count = polygonVertices.Count;
            for (int i = 0; i < count; i++)
            {
                XPoint p1 = polygonVertices[i];
                XPoint p2 = polygonVertices[(i + 1) % count];

                if (FindIntersection(p1.X, p1.Y, p2.X, p2.Y,
                                     line.X1, line.Y1, line.X2, line.Y2,
                                     out double ix, out double iy))
                {
                    intersections.Add(new XPoint(ix, iy));
                }
            }

            intersections = intersections.Distinct()
                .OrderBy(p => Distance(line.X1, line.Y1, p.X, p.Y))
                .ToList();

            if (intersections.Count == 2)
            {
                line.X1 = intersections[0].X;
                line.Y1 = intersections[0].Y;
                line.X2 = intersections[1].X;
                line.Y2 = intersections[1].Y;
            }
            else if (intersections.Count == 1)
            {
                if (IsPointInsidePolygon(line.X1, line.Y1, polygonVertices))
                {
                    line.X2 = intersections[0].X;
                    line.Y2 = intersections[0].Y;
                }
                else
                {
                    line.X1 = intersections[0].X;
                    line.Y1 = intersections[0].Y;
                }
            }

            await Task.CompletedTask;
        }

        private static bool IsPointInsidePolygon(double x, double y, List<XPoint> polygonVertices)
        {
            int count = polygonVertices.Count;
            bool inside = false;

            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                double xi = polygonVertices[i].X, yi = polygonVertices[i].Y;
                double xj = polygonVertices[j].X, yj = polygonVertices[j].Y;

                bool intersect = ((yi > y) != (yj > y)) &&
                                 (x < (xj - xi) * (y - yi) / (yj - yi) + xi);
                if (intersect) inside = !inside;
            }

            return inside;
        }

        /// <summary>
        /// Ustawia końce linii na przecięcia z okręgiem (łukiem).
        /// Działa zarówno dla linii za krótkich (rozciąga), jak i za długich (przycina).
        /// Filtr arcBaseY ogranicza do górnej części okręgu (części łuku).
        /// </summary>
        public static async Task ExtendOrShortenLineToCircle(
        XLineShape line,
        XPoint arcCenter, double radius, double? arcBaseY = null)
            {
            double dx = line.X2 - line.X1;
            double dy = line.Y2 - line.Y1;
            if (Math.Abs(dx) < 1e-9 && Math.Abs(dy) < 1e-9) return;

            double fx = line.X1 - arcCenter.X;
            double fy = line.Y1 - arcCenter.Y;

            double a = dx * dx + dy * dy;
            double b = 2 * (fx * dx + fy * dy);
            double c = (fx * fx + fy * fy) - (radius * radius);

            double discriminant = b * b - 4 * a * c;
            if (discriminant < 0) return;

            discriminant = Math.Sqrt(discriminant);
            double t1 = (-b - discriminant) / (2 * a);
            double t2 = (-b + discriminant) / (2 * a);

            var candidates = new List<(double T, double X, double Y)>();

            void TryAdd(double t)
            {
                double ix = line.X1 + t * dx;
                double iy = line.Y1 + t * dy;

                // Filtr: tylko górna część okręgu (dla łuków); dla pełnego okręgu arcBaseY = null
                if (arcBaseY.HasValue && iy > arcBaseY.Value + 0.001) return;

                candidates.Add((t, ix, iy));
            }

            TryAdd(t1);
            TryAdd(t2);

            if (candidates.Count < 2) return;

            var sorted = candidates.OrderBy(c => c.T).ToList();
            var first = sorted.First();
            var last = sorted.Last();

            _logger.LogDebug($"[ExtendOrShortenLineToCircle] line=({line.X1:F1},{line.Y1:F1})→" +
                             $"({line.X2:F1},{line.Y2:F1}) → " +
                             $"({first.X:F1},{first.Y:F1})→({last.X:F1},{last.Y:F1})");

            line.X1 = first.X;
            line.Y1 = first.Y;
            line.X2 = last.X;
            line.Y2 = last.Y;
        }

        public static async Task ShortenLineToShape(XLineShape line, List<(XPoint Start, XPoint End)> edges)
        {
            var intersections = new List<XPoint>();

            foreach (var (start, end) in edges)
            {
                if (FindIntersection(start.X, start.Y, end.X, end.Y,
                                     line.X1, line.Y1, line.X2, line.Y2,
                                     out double ix, out double iy))
                {
                    intersections.Add(new XPoint(ix, iy));
                }
            }

            intersections = intersections
                .Distinct()
                .OrderBy(p => Distance(line.X1, line.Y1, p.X, p.Y))
                .ToList();

            if (intersections.Count >= 2)
            {
                line.X1 = intersections[0].X;
                line.Y1 = intersections[0].Y;
                line.X2 = intersections[^1].X;
                line.Y2 = intersections[^1].Y;
            }
            else if (intersections.Count == 1)
            {
                var vertices = edges
                    .SelectMany(e => new[] { e.Start, e.End })
                    .Distinct()
                    .ToList();

                if (IsPointInsidePolygon(line.X1, line.Y1, vertices))
                {
                    line.X2 = intersections[0].X;
                    line.Y2 = intersections[0].Y;
                }
                else
                {
                    line.X1 = intersections[0].X;
                    line.Y1 = intersections[0].Y;
                }
            }

            await Task.CompletedTask;
        }

        public static async Task ShortenLineInsideShape(XLineShape line, BoundingBox shapeBox)
        {
            var intersections = new List<XPoint>();

            CheckEdgeIntersection(shapeBox.X, shapeBox.Y, shapeBox.X + shapeBox.Width, shapeBox.Y, line, intersections);
            CheckEdgeIntersection(shapeBox.X + shapeBox.Width, shapeBox.Y, shapeBox.X + shapeBox.Width, shapeBox.Y + shapeBox.Height, line, intersections);
            CheckEdgeIntersection(shapeBox.X, shapeBox.Y + shapeBox.Height, shapeBox.X + shapeBox.Width, shapeBox.Y + shapeBox.Height, line, intersections);
            CheckEdgeIntersection(shapeBox.X, shapeBox.Y, shapeBox.X, shapeBox.Y + shapeBox.Height, line, intersections);

            intersections = intersections.Distinct()
                .OrderBy(p => Distance(line.X1, line.Y1, p.X, p.Y))
                .ToList();

            if (intersections.Count == 2)
            {
                line.X1 = intersections[0].X;
                line.Y1 = intersections[0].Y;
                line.X2 = intersections[1].X;
                line.Y2 = intersections[1].Y;
            }
            else if (intersections.Count == 1)
            {
                if (shapeBox.Contains(line.X1, line.Y1))
                {
                    line.X2 = intersections[0].X;
                    line.Y2 = intersections[0].Y;
                }
                else
                {
                    line.X1 = intersections[0].X;
                    line.Y1 = intersections[0].Y;
                }
            }

            await Task.CompletedTask;
        }

        public static async Task ShortenLineInsideEdges(
        XLineShape line,
        List<(XPoint Start, XPoint End)> edges,
        XPoint arcCenter, double radius,
        double? arcBaseY = null)
        {
            var intersections = new List<XPoint>();

            foreach (var edge in edges)
            {
                if (FindIntersection(edge.Start.X, edge.Start.Y, edge.End.X, edge.End.Y,
                                     line.X1, line.Y1, line.X2, line.Y2,
                                     out double ix, out double iy))
                {
                    if (intersections.All(p => Distance(p.X, p.Y, ix, iy) > 0.1))
                        intersections.Add(new XPoint(ix, iy));
                }
            }

            intersections = intersections
                .Distinct()
                .OrderBy(p => Distance(line.X1, line.Y1, p.X, p.Y))
                .ToList();

            if (intersections.Count >= 2)
            {
                line.X1 = intersections[0].X;
                line.Y1 = intersections[0].Y;
                line.X2 = intersections[^1].X;
                line.Y2 = intersections[^1].Y;
            }
            else if (intersections.Count == 1)
            {
                bool startInside = IsPointInsideEdges(line.X1, line.Y1, edges);
                bool endInside = IsPointInsideEdges(line.X2, line.Y2, edges);

                if (startInside && !endInside)
                {
                    line.X2 = intersections[0].X;
                    line.Y2 = intersections[0].Y;
                }
                else if (!startInside && endInside)
                {
                    line.X1 = intersections[0].X;
                    line.Y1 = intersections[0].Y;
                }
            }

            await Task.CompletedTask;
        }

        private static bool IsPointInsideEdges(
        double x, double y,
        List<(XPoint Start, XPoint End)> edges,
        XPoint? arcCenter = null, double arcRadius = 0)
        {
            int intersections = 0;

            foreach (var edge in edges)
            {
                double x1 = edge.Start.X, y1 = edge.Start.Y;
                double x2 = edge.End.X, y2 = edge.End.Y;

                if ((y1 > y) != (y2 > y))
                {
                    double intersectX = x1 + (y - y1) * (x2 - x1) / (y2 - y1);
                    if (intersectX > x) intersections++;
                }
            }

            // ⭐ USUŃ check arcCenter – fałszywie klasyfikuje punkty na okręgu
            return (intersections % 2) == 1;
        }

        private static bool IsPointOnSegment(XPoint start, XPoint end, XPoint point)
        {
            double crossProduct = (point.Y - start.Y) * (end.X - start.X) - (point.X - start.X) * (end.Y - start.Y);
            if (Math.Abs(crossProduct) > 0.001) return false;

            double dotProduct = (point.X - start.X) * (end.X - start.X) + (point.Y - start.Y) * (end.Y - start.Y);
            if (dotProduct < 0) return false;

            double squaredLength = (end.X - start.X) * (end.X - start.X) + (end.Y - start.Y) * (end.Y - start.Y);
            if (dotProduct > squaredLength) return false;

            return true;
        }

        private static List<XPoint> FindCircleLineIntersections(XPoint center, double radius, XLineShape line)
        {
            var intersections = new List<XPoint>();

            double dx = line.X2 - line.X1;
            double dy = line.Y2 - line.Y1;
            double fx = line.X1 - center.X;
            double fy = line.Y1 - center.Y;

            double a = dx * dx + dy * dy;
            double b = 2 * (fx * dx + fy * dy);
            double c = (fx * fx + fy * fy) - (radius * radius);

            double discriminant = b * b - 4 * a * c;
            if (discriminant < 0) return intersections;

            discriminant = Math.Sqrt(discriminant);
            double t1 = (-b - discriminant) / (2 * a);
            double t2 = (-b + discriminant) / (2 * a);

            if (t1 >= 0 && t1 <= 1)
            {
                double ix = line.X1 + t1 * dx;
                double iy = line.Y1 + t1 * dy;
                if (iy <= center.Y) intersections.Add(new XPoint(ix, iy));
            }

            if (t2 >= 0 && t2 <= 1)
            {
                double ix = line.X1 + t2 * dx;
                double iy = line.Y1 + t2 * dy;
                if (iy <= center.Y) intersections.Add(new XPoint(ix, iy));
            }

            return intersections;
        }

        private static void FindCircleIntersections(XCircleShape circle, XLineShape line, ref List<XPoint> intersections)
        {
            double dx = line.X2 - line.X1;
            double dy = line.Y2 - line.Y1;
            double fx = line.X1 - circle.X;
            double fy = line.Y1 - circle.Y;

            double a = dx * dx + dy * dy;
            double b = 2 * (fx * dx + fy * dy);
            double c = (fx * fx + fy * fy) - (circle.Radius * circle.Radius);

            double discriminant = b * b - 4 * a * c;
            if (discriminant < 0) return;

            discriminant = Math.Sqrt(discriminant);
            double t1 = (-b - discriminant) / (2 * a);
            double t2 = (-b + discriminant) / (2 * a);

            if (t1 >= 0 && t1 <= 1)
                intersections.Add(new XPoint(line.X1 + t1 * dx, line.Y1 + t1 * dy));

            if (t2 >= 0 && t2 <= 1)
                intersections.Add(new XPoint(line.X1 + t2 * dx, line.Y1 + t2 * dy));
        }

        private static bool IsPointInsideCircle(double x, double y, XCircleShape circle)
        {
            double dx = x - circle.X;
            double dy = y - circle.Y;
            return (dx * dx + dy * dy) < (circle.Radius * circle.Radius) - 0.001;
        }

        // =====================================================================
        // NORMALIZACJA POZYCJI
        // =====================================================================

        public static async Task ShiftAllShapesToPositiveQuadrant(List<IShapeDC> shapes)
        {
            if (shapes == null || !shapes.Any()) return;

            double minX = shapes.Min(s => s.Points.Min(p => p.X));
            double minY = shapes.Min(s => s.Points.Min(p => p.Y));

            double shiftX = minX < 0 ? -minX : 0;
            double shiftY = minY < 0 ? -minY : 0;

            foreach (var shape in shapes)
                shape.Move(shiftX, shiftY);

            await Task.CompletedTask;
        }


        public static Task UstawPozycjeXiYnaZero(List<IShapeDC> shapes)
        {
            if (shapes == null || shapes.Count == 0)
                return Task.CompletedTask;

            double minX = double.PositiveInfinity;
            double minY = double.PositiveInfinity;

            // 1. Znajdź globalne minimum w układzie nominalnym
            foreach (var shape in shapes)
            {
                if (shape == null)
                    continue;

                var points = shape.GetNominalPoints();

                if (points == null || points.Count == 0)
                    continue;

                foreach (var point in points)
                {
                    if (point.IsEmpty ||
                        !double.IsFinite(point.X) ||
                        !double.IsFinite(point.Y))
                        continue;

                    minX = Math.Min(minX, point.X);
                    minY = Math.Min(minY, point.Y);
                }
            }

            if (!double.IsFinite(minX) || !double.IsFinite(minY))
                return Task.CompletedTask;

            // 2. Oblicz przesunięcie
            double offsetX = minX < 0 ? -minX : 0;
            double offsetY = minY < 0 ? -minY : 0;

            if (offsetX == 0 && offsetY == 0)
                return Task.CompletedTask;

            // 3. Przesuń wszystkie elementy
            foreach (var shape in shapes)
            {
                if (shape == null)
                    continue;

                shape.Move(offsetX, offsetY);
            }

            return Task.CompletedTask;
        }


        // =====================================================================
        // SKALOWANIE ZBIORU KSZTAŁTÓW
        // =====================================================================

        /// <summary>
        /// Skaluje WSZYSTKIE kształty proporcjonalnie (jedna skala).
        /// ⭐ Poprawka: pomija XLineShape przy nadpisywaniu Szerokosc/Wysokosc,
        /// filtruje zerowe bbox.
        /// </summary>
        public static void SkalujShapesDoWymiarowZachowujacProporcje(
            List<IShapeDC> shapes,
            double docelowaSzerokosc,
            double docelowaWysokosc)
        {
            if (shapes == null || shapes.Count == 0) return;

            foreach (var shape in shapes)
            {
                _logger.LogDebug(
                    $"🔎 BBOX DIAGNOSTYKA: {shape.GetType().Name} " +
                    $"ID={shape.ID}");

                _logger.LogDebug(
                    $"   Szerokosc={shape.Szerokosc:F2}, " +
                    $"Wysokosc={shape.Wysokosc:F2}");

                var bbox = shape.GetBoundingBox();

                _logger.LogDebug(
                    $"   GetBoundingBox: " +
                    $"X={bbox.X:F2}, Y={bbox.Y:F2}, " +
                    $"W={bbox.Width:F2}, H={bbox.Height:F2}");

                if (shape is XCircleShape circle)
                {
                    _logger.LogDebug(
                        $"   Circle: X={circle.X:F2}, " +
                        $"Y={circle.Y:F2}, " +
                        $"Radius={circle.Radius:F2}, " +
                        $"Points={circle.Points?.Count ?? 0}");

                    foreach (var p in circle.Points.Take(4))
                    {
                        _logger.LogDebug(
                            $"      Point: X={p.X:F2}, Y={p.Y:F2}");
                    }
                }
            }


            var (minX, minY, maxX, maxY) = ObliczWspolnyBBox(shapes);

            double aktualnaSzerokosc = maxX - minX;
            double aktualnaWysokosc = maxY - minY;

            if (aktualnaSzerokosc < 0.001 || aktualnaWysokosc < 0.001)
            {
                _logger.LogDebug("⚠️ SkalujShapesDoWymiarowZachowujacProporcje: zerowy bbox, pomijam");
                return;
            }

            double skala = Math.Min(
                docelowaSzerokosc / aktualnaSzerokosc,
                docelowaWysokosc / aktualnaWysokosc);

            double nowaSzerokosc = aktualnaSzerokosc * skala;
            double nowaWysokosc = aktualnaWysokosc * skala;
            double offsetX = (docelowaSzerokosc - nowaSzerokosc) / 2.0 - minX * skala;
            double offsetY = (docelowaWysokosc - nowaWysokosc) / 2.0 - minY * skala;

            _logger.LogDebug($"📐 SkalujShapes (proporcje): {aktualnaSzerokosc:F1}x{aktualnaWysokosc:F1} → " +
                              $"{nowaSzerokosc:F1}x{nowaWysokosc:F1} " +
                              $"(skala={skala:F4}, offset=({offsetX:F1},{offsetY:F1}))");

            foreach (var shape in shapes)
            {
                shape.Transform(skala, skala, offsetX, offsetY);

                // ⭐ Pomiń XLineShape – Transform już ustawił Szerokosc/Wysokosc
                if (shape is not XLineShape)
                {
                    shape.Szerokosc = docelowaSzerokosc;
                    shape.Wysokosc = docelowaWysokosc;
                }
            }
        }

        /// <summary>
        /// Skaluje WSZYSTKIE kształty z osobnymi skalami X i Y (rozciąga).
        /// ⭐ Poprawka: pomija XLineShape, filtruje zerowe bbox.
        /// </summary>

        public static void SkalujShapesDoWymiarowRozciagajac(
            List<IShapeDC> shapes,
            double docelowaSzerokosc,
            double docelowaWysokosc)
        {
            if (shapes == null || shapes.Count == 0)
                return;

            if (docelowaSzerokosc <= 0 || docelowaWysokosc <= 0)
            {
                _logger.LogDebug(
                    "⚠️ SkalujShapesDoWymiarowRozciagajac: " +
                    "Nieprawidłowe wymiary docelowe.");
                return;
            }

            // 1. Obliczamy BBox wyłącznie na podstawie obiektów konturu.
            // Linie podziału nie wpływają na skalowanie okna.
            var shapesKonturu = shapes
                .Where(shape => shape is not XLineShape)
                .ToList();

            var shapesDoObwiedni = shapesKonturu.Count > 0
                ? shapesKonturu
                : shapes.ToList();

            var (minX, minY, maxX, maxY) =
                ObliczWspolnyBBox(shapesDoObwiedni);

            double aktualnaSzerokosc = maxX - minX;
            double aktualnaWysokosc = maxY - minY;

            if (aktualnaSzerokosc < 0.001 ||
                aktualnaWysokosc < 0.001)
            {
                _logger.LogDebug(
                    "⚠️ SkalujShapesDoWymiarowRozciagajac: zerowy BBox.");
                return;
            }

            // 2. Współczynniki skalowania.
            double scaleX = docelowaSzerokosc / aktualnaSzerokosc;
            double scaleY = docelowaWysokosc / aktualnaWysokosc;

            double offsetX = -minX * scaleX;
            double offsetY = -minY * scaleY;

            _logger.LogDebug(
                $"📐 Skalowanie: " +
                $"{aktualnaSzerokosc:F2}x{aktualnaWysokosc:F2} → " +
                $"{docelowaSzerokosc:F2}x{docelowaWysokosc:F2} | " +
                $"scaleX={scaleX:F5}, scaleY={scaleY:F5}");

            // 3. Zapamiętujemy kierunki linii.
            var kierunkiOsiowe =
                ZapamietajKierunkiOsiowe(shapes.OfType<XLineShape>());

            // Zachowujemy pierwotną kolejność obiektów.
            var shapesWKolejnosci = shapes.ToList();

            // 4. Transformacja wszystkich obiektów.
            foreach (var shape in shapesWKolejnosci)
            {
                if (shape is XLineShape line)
                {
                    _logger.LogDebug(
                        $"🔵 PRZED LINE " +
                        $"{line.ID.Substring(0, Math.Min(8, line.ID.Length))}: " +
                        $"({line.X1:F2};{line.Y1:F2}) → " +
                        $"({line.X2:F2};{line.Y2:F2})");
                }

                // Każdy obiekt otrzymuje tę samą transformację współrzędnych.
                shape.Transform(
                    scaleX,
                    scaleY,
                    offsetX,
                    offsetY);

                // 5. Obsługa okręgu.
                if (shape is XCircleShape circle)
                {
                    // Nie ustawiamy ponownie Szerokosc i Wysokosc!
                    // Obie właściwości w obecnej klasie korzystają z Radius.
                    // Promień jest aktualizowany przez Transform().

                    _logger.LogDebug(
                        $"⭕ OKRĄG PO TRANSFORM: " +
                        $"X={circle.X:F2}, Y={circle.Y:F2}, " +
                        $"Radius={circle.Radius:F2}, " +
                        $"Szerokosc={circle.Szerokosc:F2}, " +
                        $"Wysokosc={circle.Wysokosc:F2}");
                }
                else if (shape is not XLineShape)
                {
                    // Pozostałe kształty zachowują dotychczasowy mechanizm.
                    shape.Szerokosc = docelowaSzerokosc;
                    shape.Wysokosc = docelowaWysokosc;
                }

                if (shape is XLineShape linePo)
                {
                    _logger.LogDebug(
                        $"🔴 PO LINE " +
                        $"{linePo.ID.Substring(0, Math.Min(8, linePo.ID.Length))}: " +
                        $"({linePo.X1:F2};{linePo.Y1:F2}) → " +
                        $"({linePo.X2:F2};{linePo.Y2:F2})");
                }
            }

            // 6. Przywracamy kierunki pionowe i poziome.
            PrzywrocKierunkiOsiowe(kierunkiOsiowe);

            _logger.LogDebug(
                "✅ SkalujShapesDoWymiarowRozciagajac: " +
                "skalowanie zakończone.");
        }

        private static Dictionary<XLineShape, bool> ZapamietajKierunkiOsiowe(
            IEnumerable<XLineShape> lines)
        {
            var result = new Dictionary<XLineShape, bool>();

            foreach (var line in lines)
            {
                double dx = Math.Abs(line.X2 - line.X1);
                double dy = Math.Abs(line.Y2 - line.Y1);

                // Pion/poziom wymuszany przez narzędzie rysowania albo przez
                // aktualną geometrię musi pozostać takim samym po zmianie
                // wymiarów. Linie rzeczywiście skośne pozostają bez zmian.
                bool jestOsiowa = line.RuchomySlupek || line.PionPoziom ||
                                  dx < Tolerance || dy < Tolerance;
                if (jestOsiowa)
                    result[line] = line.RuchomySlupek || dx <= dy;
            }

            return result;
        }

        private static void PrzywrocKierunkiOsiowe(
            IReadOnlyDictionary<XLineShape, bool> kierunkiOsiowe)
        {
            foreach (var (line, pionowa) in kierunkiOsiowe)
            {
                if (pionowa)
                {
                    line.UpdatePoints(new List<XPoint>
                    {
                        new(line.X1, line.Y1),
                        new(line.X1, line.Y2)
                    });
                }
                else
                {
                    line.UpdatePoints(new List<XPoint>
                    {
                        new(line.X1, line.Y1),
                        new(line.X2, line.Y1)
                    });
                }
            }
        }

        /// <summary>
        /// Skaluje kształty osiami – zmiana szerokości nie zmienia wysokości.
        /// ⭐ Poprawka: pomija XLineShape.
        /// </summary>
        public static void SkalujShapesOsiami(
            List<IShapeDC> shapes,
            double staraSzerokosc,
            double staraWysokosc,
            double nowaSzerokosc,
            double nowaWysokosc)
        {
            if (shapes == null || shapes.Count == 0) return;
            if (staraSzerokosc < 0.001 || staraWysokosc < 0.001)
            {
                _logger.LogDebug("⚠️ SkalujShapesOsiami: zerowa stara szerokość/wysokość, pomijam");
                return;
            }

            double scaleX = nowaSzerokosc / staraSzerokosc;
            double scaleY = nowaWysokosc / staraWysokosc;

            _logger.LogDebug($"📐 SkalujShapesOsiami: scaleX={scaleX:F4}, scaleY={scaleY:F4}");

            foreach (var shape in shapes)
            {
                shape.Transform(scaleX, scaleY, 0, 0);

                if (shape is not XLineShape)
                {
                    shape.Szerokosc = nowaSzerokosc;
                    shape.Wysokosc = nowaWysokosc;
                }
            }
        }

        /// <summary>
        /// ⭐ Poprawka: filtruje zerowe bbox, żeby nie psuć wspólnego bboxa.
        /// </summary>

        private static (double MinX, double MinY, double MaxX, double MaxY)
        ObliczWspolnyBBox(List<IShapeDC> shapes)
        {
            double minX = double.PositiveInfinity;
            double minY = double.PositiveInfinity;
            double maxX = double.NegativeInfinity;
            double maxY = double.NegativeInfinity;

            void DodajPunkt(double x, double y)
            {
                if (!double.IsFinite(x) || !double.IsFinite(y))
                    return;

                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }

            if (shapes == null || shapes.Count == 0)
                return (0, 0, 0, 0);

            foreach (var shape in shapes)
            {
                if (shape == null)
                    continue;

                // -------------------------------------------------
                // 1. OKRĄG – obliczamy BBox bezpośrednio z promienia
                // -------------------------------------------------
                if (shape is XCircleShape circle)
                {
                    double x = circle.X;
                    double y = circle.Y;
                    double radius = Math.Abs(circle.Radius);

                    if (!double.IsFinite(x) ||
                        !double.IsFinite(y) ||
                        !double.IsFinite(radius) ||
                        radius <= 0)
                    {
                        continue;
                    }

                    DodajPunkt(x - radius, y - radius);
                    DodajPunkt(x + radius, y + radius);

                    continue;
                }

                // -------------------------------------------------
                // 2. POZOSTAŁE KSZTAŁTY – punkty nominalne
                // -------------------------------------------------
                var points = shape.GetNominalPoints();

                if (points == null || points.Count == 0)
                    continue;

                foreach (var p in points)
                {
                    if (p.IsEmpty || p.IsEmpty)
                        continue;

                    DodajPunkt(p.X, p.Y);
                }
            }

            // -------------------------------------------------
            // 3. KONTROLA WYNIKU
            // -------------------------------------------------
            if (!double.IsFinite(minX) ||
                !double.IsFinite(minY) ||
                !double.IsFinite(maxX) ||
                !double.IsFinite(maxY))
            {
                return (0, 0, 0, 0);
            }

            return (minX, minY, maxX, maxY);
        }


        /// <summary>
        /// Rozciąga lub skraca linie podziału, zachowując styczność:
        /// - Pionowe: górny/dolny koniec do najbliższej poziomej ALBO do obrysu okna
        /// - Poziome: lewy/prawy koniec do najbliższej pionowej ALBO do obrysu okna
        /// 
        /// W przeciwieństwie do ExtendLinesToShapes – każda linia idzie OSOBNO
        /// (nawet jeśli grupa jest niekoliniowa), a końce są przyciągane do
        /// najbliższej PRZECINAJĄCEJ linii, nie do granic całego obrysu.
        /// </summary>
        /// <summary>
        /// Rozciąga lub skraca linie podziału, zachowując styczność:
        /// - Pionowe: górny/dolny koniec do najbliższej poziomej ALBO do obrysu okna
        /// - Poziome: lewy/prawy koniec do najbliższej pionowej ALBO do obrysu okna
        /// 
        /// W przeciwieństwie do ExtendLinesToShapes – każda linia idzie OSOBNO
        /// (nawet jeśli grupa jest niekoliniowa), a końce są przyciągane do
        /// najbliższej PRZECINAJĄCEJ linii, nie do granic całego obrysu.
        /// </summary>
        public static async Task ExtendOrShortenLinesWithTangencyAsync(
      List<IShapeDC> shapes,
      double tolerancja = 0.5)
        {
            var closedShapes = shapes.Where(s => s is not XLineShape).ToList();
            var lines = shapes.OfType<XLineShape>().ToList();

            if (closedShapes.Count == 0 || lines.Count == 0)
                return;

            double minX = closedShapes.Min(s => s.GetBoundingBox().Left);
            double maxX = closedShapes.Max(s => s.GetBoundingBox().Right);
            double minY = closedShapes.Min(s => s.GetBoundingBox().Top);
            double maxY = closedShapes.Max(s => s.GetBoundingBox().Bottom);

            _logger.LogDebug($"📐 ExtendOrShortenLinesWithTangency: obrys " +
                              $"X[{minX:F1}..{maxX:F1}] Y[{minY:F1}..{maxY:F1}]");

            // ─────────────────────────────────────────────────────────────
            // 1. PIONOWE
            // ─────────────────────────────────────────────────────────────
            var pionowe = lines.Where(l => Math.Abs(l.X2 - l.X1) < Tolerance).ToList();

            foreach (var pionowa in pionowe)
            {
                double x = (pionowa.X1 + pionowa.X2) / 2.0;

                // Poziome, które przecinają tę pionową (X pionowej w zakresie X poziomej)
                var poziomePrzecinajace = lines
                    .Where(l => Math.Abs(l.Y2 - l.Y1) < Tolerance)
                    .Where(l => l != pionowa)
                    .Select(l => new { L = l, Y = (l.Y1 + l.Y2) / 2.0, X1 = Math.Min(l.X1, l.X2), X2 = Math.Max(l.X1, l.X2) })
                    .Where(o => x >= o.X1 - tolerancja && x <= o.X2 + tolerancja)
                    .Select(o => o.Y)
                    .Distinct()
                    .OrderBy(y => y)
                    .ToList();

                double gornyKoniec = Math.Min(pionowa.Y1, pionowa.Y2);
                double dolnyKoniec = Math.Max(pionowa.Y1, pionowa.Y2);

                // ⭐ Logika: górny koniec pionowej przyciągnij do najbliższej poziomej
                //    POWYŻEJ lub równej — ale nie dalej niż obrys.
                //    Jeśli brak poziomej powyżej → obrys (minY).
                var poziomychPowyzej = poziomePrzecinajace
                    .Where(y => y <= gornyKoniec + tolerancja)
                    .ToList();
                var poziomychPonizej = poziomePrzecinajace
                    .Where(y => y >= dolnyKoniec - tolerancja)
                    .ToList();

                // ⭐ KLUCZOWA ZMIANA: rozważ obrys jako "linię" o Y=minY/maxY
                //    Dopasuj do najbliższej z {obrys, poziome}
                double yGora = minY;
                if (poziomychPowyzej.Any())
                    yGora = Math.Max(minY, poziomychPowyzej.Max());

                double yDol = maxY;
                if (poziomychPonizej.Any())
                    yDol = Math.Min(maxY, poziomychPonizej.Min());

                if (yGora >= yDol)
                {
                    _logger.LogDebug($"   ⚠️ Pionowa {pionowa.ID?.Substring(0, 8)}: " +
                                      $"yGora({yGora:F1}) >= yDol({yDol:F1}) — pomijam");
                    continue;
                }

                _logger.LogDebug($"   📏 Pionowa X={x:F1}: Y[{gornyKoniec:F1}..{dolnyKoniec:F1}] → [{yGora:F1}..{yDol:F1}]");

                pionowa.X1 = x;
                pionowa.Y1 = yGora;
                pionowa.X2 = x;
                pionowa.Y2 = yDol;
            }

            // ─────────────────────────────────────────────────────────────
            // 2. POZIOME
            // ─────────────────────────────────────────────────────────────
            var poziome = lines.Where(l => Math.Abs(l.Y2 - l.Y1) < Tolerance).ToList();

            foreach (var pozioma in poziome)
            {
                double y = (pozioma.Y1 + pozioma.Y2) / 2.0;

                // Pionowe, które przecinają tę poziomą
                // ⭐ ALE: pionowa MUSI być W ŚRODKU poziomej, nie na końcu!
                //    W przeciwnym razie pionowa leżąca na końcu poziomej
                //    nie pozwalałaby jej rozciągnąć do pełnej szerokości.
                var pionowePrzecinajace = lines
                    .Where(l => Math.Abs(l.X2 - l.X1) < Tolerance)
                    .Where(l => l != pozioma)
                    .Select(l => new { L = l, X = (l.X1 + l.X2) / 2.0, Y1 = Math.Min(l.Y1, l.Y2), Y2 = Math.Max(l.Y1, l.Y2) })
                    .Where(o => y >= o.Y1 - tolerancja && y <= o.Y2 + tolerancja)
                    .Select(o => o.X)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                double lewyKoniec = Math.Min(pozioma.X1, pozioma.X2);
                double prawyKoniec = Math.Max(pozioma.X1, pozioma.X2);

                // ⭐ KLUCZOWA POPRAWKA: nie ograniczaj do pionowych na końcach poziomej
                //    Tylko do tych, które są WEWNĄTRZ (lewy < x < prawy) w stosunku do
                //    aktualnych końców poziomej ZE STREFĄ TOLERANCJI.

                // Lewy koniec: najbliższa pionowa PO LEWEJ od aktualnego lewego końca
                // (jeśli istnieje). Inaczej — minX.
                var pionowychPoLewej = pionowePrzecinajace
                    .Where(x => x < lewyKoniec - tolerancja)   // ⭐ ściśle mniejsze
                    .ToList();

                // Prawy koniec: najbliższa pionowa PO PRAWEJ
                var pionowychPoPrawej = pionowePrzecinajace
                    .Where(x => x > prawyKoniec + tolerancja)   // ⭐ ściśle większe
                    .ToList();

                double xLewy = pionowychPoLewej.Any() ? pionowychPoLewej.Max() : minX;
                double xPrawy = pionowychPoPrawej.Any() ? pionowychPoPrawej.Min() : maxX;

                // ⭐ Gdyby się okazało że po korekcie xLewy > xPrawy — rozciągnij do obrysu
                if (xLewy >= xPrawy)
                {
                    _logger.LogDebug($"   ⚠️ Pozioma Y={y:F1}: xLewy({xLewy:F1}) >= xPrawy({xPrawy:F1}) — używam obrysu");
                    xLewy = minX;
                    xPrawy = maxX;
                }

                _logger.LogDebug($"   📏 Pozioma Y={y:F1}: X[{lewyKoniec:F1}..{prawyKoniec:F1}] → [{xLewy:F1}..{xPrawy:F1}]");

                pozioma.X1 = xLewy;
                pozioma.Y1 = y;
                pozioma.X2 = xPrawy;
                pozioma.Y2 = y;
            }

            await Task.CompletedTask;
        }

        /// <summary>
        /// Skaluje WSZYSTKIE shapes do nowych wymiarów, używając STARYCH wymiarów
        /// jako bazy proporcji (a nie aktualnego bboxa).
        ///
        /// Różnica względem SkalujShapesDoWymiarowRozciagajac:
        ///   • tamta bierze GetBoundingBox() z aktualnego stanu shapes
        ///     → jeśli rama ma już Szerokosc=2500, to bbox=2500 i scaleX=1 → nic nie skaluje
        ///   • ta bierze jawne stare wymiary (1250) i skaluje proporcjonalnie
        ///     → linia X=500 * (2500/1250) = X=1000, niezależnie od Szerokosc ramy
        ///
        /// Explicit obsługuje XLineShape (skaluje X1/X2/Y1/Y2), bo Transform
        /// dla XLineShape może nie aktualizować tych pól (tylko Points).
        /// </summary>
        public static void SkalujShapesDoWymiarowRozciagajacZeStarymiWymiarami(
            List<IShapeDC> shapes,
            double staraSzerokosc,
            double staraWysokosc,
            double nowaSzerokosc,
            double nowaWysokosc)
        {
            if (shapes == null || !shapes.Any())
            {
                _logger.LogDebug("⚠️ SkalujShapesZeStarymiWymiarami: brak shapes");
                return;
            }

            if (staraSzerokosc <= 0.01 || staraWysokosc <= 0.01)
            {
                _logger.LogDebug($"⚠️ SkalujShapesZeStarymiWymiarami: nieprawidłowe stare wymiary " +
                                  $"({staraSzerokosc}x{staraWysokosc}) — fallback na aktualne");
                SkalujShapesDoWymiarowRozciagajac(shapes, nowaSzerokosc, nowaWysokosc);
                return;
            }

            double scaleX = nowaSzerokosc / staraSzerokosc;
            double scaleY = nowaWysokosc / staraWysokosc;

            _logger.LogDebug($"📐 SkalujShapesZeStarymiWymiarami: " +
                              $"{staraSzerokosc:F1}x{staraWysokosc:F1} → {nowaSzerokosc:F1}x{nowaWysokosc:F1} " +
                              $"(scaleX={scaleX:F4}, scaleY={scaleY:F4})");

            int zmienioneLinie = 0;
            int zmienioneInne = 0;

            foreach (var shape in shapes)
            {
                if (shape == null) continue;

                if (shape is XLineShape line)
                {
                    // ⭐ Explicit: skaluj X1/Y1/X2/Y2 proporcjonalnie od (0,0)
                    _logger.LogDebug($"   🔵 PRZED LINE {line.ID?.Substring(0, Math.Min(8, line.ID?.Length ?? 0))}: " +
                                      $"({line.X1:F2};{line.Y1:F2}) → ({line.X2:F2};{line.Y2:F2})");

                    line.X1 *= scaleX;
                    line.Y1 *= scaleY;
                    line.X2 *= scaleX;
                    line.Y2 *= scaleY;

                    _logger.LogDebug($"   🔴 PO LINE {line.ID?.Substring(0, Math.Min(8, line.ID?.Length ?? 0))}: " +
                                      $"({line.X1:F2};{line.Y1:F2}) → ({line.X2:F2};{line.Y2:F2})");

                    line.Szerokosc = nowaSzerokosc;
                    line.Wysokosc = nowaWysokosc;
                    zmienioneLinie++;
                }
                else
                {
                    // ⭐ Inne shapes: Transform + explicit Szerokosc/Wysokosc
                    shape.Transform(scaleX, scaleY, 0, 0);
                    shape.Szerokosc = nowaSzerokosc;
                    shape.Wysokosc = nowaWysokosc;
                    zmienioneInne++;
                }
            }

            _logger.LogDebug($"✅ SkalujShapesZeStarymiWymiarami: " +
                              $"linii={zmienioneLinie}, innych={zmienioneInne}");
        }

        /// <summary>
        /// Wydłuża lub przycina linie podziału tak, aby ich punkty końcowe były ZAWSZE styczne
        /// do najbliższej przeszkody (innej linii lub krawędzi regionu).
        ///
        /// W przeciwieństwie do ExtendOrShortenLinesWithTangencyAsync:
        ///   • Działa na REGIONACH (grupach zamkniętych kształtów), nie na całym obrysie.
        ///   • Obsługuje linie SKOŚNE (parametryzacja t).
        ///   • Obsługuje T-junction (koniec linii na innej linii).
        ///   • Przycina ORAZ wydłuża – w zależności od aktualnej pozycji końca.
        ///
        /// Algorytm dla każdej linii L:
        ///   1. Znajdź region, w którym L leży (lub który L przecina).
        ///   2. Zbierz wszystkie "przeszkody" dla L:
        ///      - inne linie (pionowe, poziome, skośne),
        ///      - krawędzie regionu (polygon lub okrąg).
        ///   3. Dla każdego końca L (start i end) znajdź najbliższy punkt
        ///      przecięcia z przeszkodą w kierunku "na zewnątrz" linii.
        ///   4. Ustaw koniec L na tym punkcie.
        ///
        /// Dzięki temu:
        ///   • Linia za krótka → wydłuży się do najbliższej przeszkody.
        ///   • Linia za długa → przytnie się do najbliższej przeszkody.
        ///   • Linia na T-junction → koniec pozostanie styczny do linii, na której leży.
        /// </summary>
        public static async Task ExtendOrShortenLinesWithTangencyV2(
            List<IShapeDC> shapes,
            double tolerancja = 0.5,
            bool przycinajDoRegionu = true,
            bool przycinajDoLinii = true)
        {
            var closedShapes = shapes.Where(s => s is not XLineShape).ToList();
            var lines = shapes.OfType<XLineShape>().ToList();

            if (closedShapes.Count == 0 || lines.Count == 0)
                return;

            // ─────────────────────────────────────────────────────────────
            // 1. Zbuduj listę regionów (każdy zamknięty kształt = region)
            //    Dla uproszczenia: każdy kształt to osobny region.
            //    Jeśli chcesz łączyć kształty w większe regiony – rozszerz tutaj.
            // ─────────────────────────────────────────────────────────────
            var regiony = closedShapes
                .Select(s => new Region
                {
                    Shape = s,
                    BBox = s.GetBoundingBox(),
                    Krawedzie = PobierzKrawedzieKsztaltu(s, s.GetBoundingBox())
                })
                .ToList();

            // ─────────────────────────────────────────────────────────────
            // 2. Dla każdej linii znajdź region, w którym leży
            // ─────────────────────────────────────────────────────────────
            foreach (var line in lines)
            {
                // Znajdź region, w którym linia leży (środek linii w regionie)
                // lub który linia przecina.
                double midX = (line.X1 + line.X2) / 2.0;
                double midY = (line.Y1 + line.Y2) / 2.0;

                var region = regiony.FirstOrDefault(r =>
                    IsPointInsideRegion(midX, midY, r, tolerancja))
                    ?? regiony.FirstOrDefault(r =>
                        LineIntersectsRegion(line, r, tolerancja));

                if (region == null)
                {
                    _logger.LogDebug($"⚠️ Linia {line.ID?.Substring(0, 8)}: brak regionu – pomijam");
                    continue;
                }

                // ─────────────────────────────────────────────────────────
                // 3. Zbierz przeszkody dla tej linii:
                //    - inne linie (wszystkie, nie tylko prostopadłe)
                //    - krawędzie regionu
                // ─────────────────────────────────────────────────────────
                var przeszkody = new List<Przeszkoda>();

                if (przycinajDoLinii)
                {
                    foreach (var other in lines)
                    {
                        if (other == line) continue;

                        // Dodaj linię jako przeszkodę (odcinek)
                        przeszkody.Add(new Przeszkoda
                        {
                            Typ = PrzeszkodaTyp.Linia,
                            X1 = other.X1,
                            Y1 = other.Y1,
                            X2 = other.X2,
                            Y2 = other.Y2,
                            Zrodlo = other
                        });
                    }
                }

                if (przycinajDoRegionu)
                {
                    foreach (var (start, end) in region.Krawedzie)
                    {
                        przeszkody.Add(new Przeszkoda
                        {
                            Typ = PrzeszkodaTyp.KrawedzRegionu,
                            X1 = start.X,
                            Y1 = start.Y,
                            X2 = end.X,
                            Y2 = end.Y,
                            Zrodlo = region.Shape
                        });
                    }
                }

                // ─────────────────────────────────────────────────────────
                // 4. Dla każdego końca linii znajdź najbliższy punkt styczny
                //    w kierunku "na zewnątrz" linii.
                // ─────────────────────────────────────────────────────────
                double dx = line.X2 - line.X1;
                double dy = line.Y2 - line.Y1;
                double dlugosc = Math.Sqrt(dx * dx + dy * dy);
                if (dlugosc < Tolerance)
                {
                    _logger.LogDebug($"⚠️ Linia {line.ID?.Substring(0, 8)}: zerowa długość – pomijam");
                    continue;
                }

                // Wektor jednostkowy wzdłuż linii (od start do end)
                double ux = dx / dlugosc;
                double uy = dy / dlugosc;

                // ── KONIEC START (X1, Y1) – szukaj w kierunku -u ──
                var (newStartX, newStartY) = ZnajdzPunktStyczny(
                    line.X1, line.Y1,
                    -ux, -uy,          // kierunek "na zewnątrz" od startu
                    przeszkody,
                    line,
                    tolerancja);

                // ── KONIEC END (X2, Y2) – szukaj w kierunku +u ──
                var (newEndX, newEndY) = ZnajdzPunktStyczny(
                    line.X2, line.Y2,
                    ux, uy,            // kierunek "na zewnątrz" od końca
                    przeszkody,
                    line,
                    tolerancja);

                // ─────────────────────────────────────────────────────────
                // 5. Ustaw nowe końce linii
                // ─────────────────────────────────────────────────────────
                if (Math.Abs(newStartX - line.X1) > 0.01 || Math.Abs(newStartY - line.Y1) > 0.01 ||
                    Math.Abs(newEndX - line.X2) > 0.01 || Math.Abs(newEndY - line.Y2) > 0.01)
                {
                    _logger.LogDebug($"📏 Linia {line.ID?.Substring(0, 8)}: " +
                                      $"({line.X1:F1},{line.Y1:F1})→({line.X2:F1},{line.Y2:F1}) " +
                                      $"⇒ ({newStartX:F1},{newStartY:F1})→({newEndX:F1},{newEndY:F1})");

                    line.X1 = newStartX;
                    line.Y1 = newStartY;
                    line.X2 = newEndX;
                    line.Y2 = newEndY;
                }
            }

            await Task.CompletedTask;
        }

        // =====================================================================
        // TYPY POMOCNICZE
        // =====================================================================

        private class Region
        {
            public IShapeDC Shape { get; set; }
            public BoundingBox BBox { get; set; }
            public List<(XPoint Start, XPoint End)> Krawedzie { get; set; }
        }

        private enum PrzeszkodaTyp
        {
            Linia,
            KrawedzRegionu
        }

        private class Przeszkoda
        {
            public PrzeszkodaTyp Typ { get; set; }
            public double X1 { get; set; }
            public double Y1 { get; set; }
            public double X2 { get; set; }
            public double Y2 { get; set; }
            public object Zrodlo { get; set; }
        }

        // =====================================================================
        // ZNAJDOWANIE PUNKTU STYCZNEGO
        // =====================================================================

        /// <summary>
        /// Znajduje najbliższy punkt styczny dla końca linii w kierunku (dirX, dirY).
        ///
        /// Algorytm:
        ///   1. Dla każdej przeszkody (odcinek) znajdź przecięcie z promieniem
        ///      wychodzącym z (startX, startY) w kierunku (dirX, dirY).
        ///   2. Odrzuć przecięcia "za" punktem startowym (t < 0) – to nas nie interesuje.
        ///   3. Spośród pozostałych wybierz najbliższe (najmniejsze t).
        ///   4. Jeśli brak przecięć – zwróć punkt startowy (bez zmian).
        ///
        /// Uwaga: dla T-junction (koniec linii leży na innej linii) promień
        ///        trafi w tę linię przy t ≈ 0 – zwrócimy ten sam punkt, co jest
        ///        poprawne (koniec pozostaje styczny).
        /// </summary>
        private static (double X, double Y) ZnajdzPunktStyczny(
            double startX, double startY,
            double dirX, double dirY,
            List<Przeszkoda> przeszkody,
            XLineShape liniaZrodlowa,
            double tolerancja)
        {
            double najlepszeT = double.PositiveInfinity;
            double najlepszeX = startX;
            double najlepszeY = startY;

            // Promień: P(t) = (startX + t*dirX, startY + t*dirY), t >= 0
            // Odcinek: Q(s) = (X1 + s*(X2-X1), Y1 + s*(Y2-Y1)), s ∈ [0, 1]

            foreach (var p in przeszkody)
            {
                // Pomiń przeszkody, które są tą samą linią (jeśli Zrodlo == liniaZrodlowa)
                if (p.Zrodlo == liniaZrodlowa)
                    continue;

                double ex = p.X2 - p.X1;
                double ey = p.Y2 - p.Y1;

                // Rozwiąż: start + t*dir = Q1 + s*e
                // [dirX  -ex] [t]   [Q1.X - startX]
                // [dirY  -ey] [s] = [Q1.Y - startY]
                double det = dirX * (-ey) - (-ex) * dirY;
                // det = -dirX*ey + ex*dirY = ex*dirY - dirX*ey

                if (Math.Abs(det) < 1e-9)
                    continue; // równoległe

                double rhsX = p.X1 - startX;
                double rhsY = p.Y1 - startY;

                double t = (rhsX * (-ey) - (-ex) * rhsY) / det;
                double s = (dirX * rhsY - dirY * rhsX) / det;

                // Tylko przecięcia "przed" punktem startowym (t >= 0)
                // oraz w obrębie odcinka (s ∈ [0, 1] z tolerancją)
                if (t < -tolerancja) continue;
                if (s < -tolerancja || s > 1 + tolerancja) continue;

                // T-junction: jeśli t ≈ 0, to koniec już leży na tej linii – OK
                // (nie zmieniamy, ale nie blokujemy innych przecięć)
                if (t < 0) t = 0;

                if (t < najlepszeT)
                {
                    najlepszeT = t;
                    najlepszeX = startX + t * dirX;
                    najlepszeY = startY + t * dirY;
                }
            }

            return (najlepszeX, najlepszeY);
        }

        // =====================================================================
        // POMOCNICZE: CZY PUNKT W REGIONIE / CZY LINIA PRZECINA REGION
        // =====================================================================

        private static bool IsPointInsideRegion(double x, double y, Region region, double tolerancja)
        {
            // Najpierw szybki test bbox
            if (x < region.BBox.Left - tolerancja || x > region.BBox.Right + tolerancja ||
                y < region.BBox.Top - tolerancja || y > region.BBox.Bottom + tolerancja)
                return false;

            // Test promienia na krawędziach regionu
            var vertices = region.Krawedzie
                .SelectMany(e => new[] { e.Start, e.End })
                .Distinct()
                .ToList();

            return IsPointInsidePolygon(x, y, vertices);
        }

        private static bool LineIntersectsRegion(XLineShape line, Region region, double tolerancja)
        {
            // Szybki test bbox
            if (!LineIntersectsBoundingBox(line, region.BBox))
                return false;

            // Test przecięć z krawędziami regionu
            foreach (var (start, end) in region.Krawedzie)
            {
                if (FindIntersection(start.X, start.Y, end.X, end.Y,
                                     line.X1, line.Y1, line.X2, line.Y2,
                                     out _, out _))
                    return true;
            }

            // Sprawdź, czy któryś koniec linii leży w regionie
            return IsPointInsideRegion(line.X1, line.Y1, region, tolerancja)
                || IsPointInsideRegion(line.X2, line.Y2, region, tolerancja);
        }

    }
}
