using Blazor.Extensions.Canvas.Canvas2D;
using GEORGE.Shared.ViewModels;

namespace GEORGE.Client.Pages.KonfiguratorOkien
{
    public class XTriangleShape : IShapeDC
    {
        // ---- Parametry bazowe (nominalne) ----
        public double BaseX1 { get; set; }      // lewy koniec podstawy
        public double BaseY { get; set; }       // Y podstawy
        public double BaseWidth { get; set; }   // szerokość podstawy
        public double Height { get; set; }      // wysokość (apex Y = BaseY - Height)

        // ◆ NOWE: pozycja X wierzchołka (nominalna).
        //   Domyślnie = środek podstawy, ale można ją przesuwać.
        public double ApexX { get; set; }

        public string NazwaObj { get; set; } = "Trójkąt";

        private double _scaleFactor = 1.0;

        public double Szerokosc { get; set; }
        public double Wysokosc { get; set; }

        public List<XPoint> NominalPoints { get; set; } = new();
        public List<XPoint> Points { get; set; } = new();

        // Orientation zostawiamy jako "preset" — ustawia ApexX przy tworzeniu,
        // ale potem ApexX można swobodnie zmieniać.
        private TriangleOrientation _orientation = TriangleOrientation.Normal;

        public string ID { get; set; } = Guid.NewGuid().ToString();
        public List<ContourSegment> ContourSegments => GetContourSegments();
        public string? KsztaltModelu { get; set; } = "XTriangleShape";

        // ---------------------------------------------------------
        public XTriangleShape(
            double startX, double startY, double endX, double endY,
            double scaleFactor = 1.0,
            TriangleOrientation orientation = TriangleOrientation.Normal)
        {
            BaseX1 = Math.Min(startX, endX);
            BaseY = Math.Max(startY, endY);
            BaseWidth = Math.Abs(endX - startX);
            Height = Math.Abs(startY - endY);
            _scaleFactor = scaleFactor;
            _orientation = orientation;

            // ◆ Ustaw ApexX wg orientacji (preset), potem można go zmieniać
            ApexX = orientation switch
            {
                TriangleOrientation.Left => BaseX1,
                TriangleOrientation.Right => BaseX1 + BaseWidth,
                _ => BaseX1 + BaseWidth / 2.0
            };

            NominalPoints = GeneratePoints();
            ApplyScaleToPoints();

            Szerokosc = BaseWidth;
            Wysokosc = Height;
        }

        // ---------------------------------------------------------
        // Generuje punkty nominalne w ustalonej kolejności: [apex, right, left]
        // Apex używa ApexX — nie jest już wymuszany na środku.
        // ---------------------------------------------------------
        private List<XPoint> GeneratePoints()
        {
            double apexX = ApexX;
            double apexY = BaseY - Height;
            double leftX = BaseX1;
            double rightX = BaseX1 + BaseWidth;

            return new List<XPoint>
            {
                new XPoint(apexX, apexY),   // [0] apex
                new XPoint(rightX, BaseY),  // [1] prawy dolny
                new XPoint(leftX, BaseY)    // [2] lewy dolny
            };
        }

        private void ApplyScaleToPoints()
        {
            Points = NominalPoints
                .Select(p => new XPoint(p.X * _scaleFactor, p.Y * _scaleFactor))
                .ToList();
        }

        // ---------------------------------------------------------
        // Aktualizacja punktów (nominalnych).
        // WAŻNE: nie wymuszamy już apexa na środku — zapisujemy jego X.
        // ---------------------------------------------------------
        public void UpdatePoints(List<XPoint> newPoints)
        {
            if (newPoints == null || newPoints.Count != 3)
                return;

            // Zakładamy, że newPoints są w kolejności [apex, right, left]
            // (tak jak zwraca GetPoints()/GetNominalPoints()).
            // Jeśli UI może podać inną kolejność — trzeba by dopasować po roli.
            var apex = newPoints[0];
            var rightBase = newPoints[1];
            var leftBase = newPoints[2];

            BaseX1 = Math.Min(leftBase.X, rightBase.X);
            BaseY = Math.Max(leftBase.Y, rightBase.Y);
            BaseWidth = Math.Abs(rightBase.X - leftBase.X);
            Height = Math.Abs(apex.Y - BaseY);

            // ◆ KLUCZ: zapisz rzeczywiste X wierzchołka
            ApexX = apex.X;

            Szerokosc = BaseWidth;
            Wysokosc = Height;

            NominalPoints = GeneratePoints();
            ApplyScaleToPoints();
        }

        // ---------------------------------------------------------
        // Wygodna metoda do przesuwania samego wierzchołka (nominalnie)
        // ---------------------------------------------------------
        public void SetApexPosition(double nominalX, double nominalY)
        {
            ApexX = nominalX;
            // Y wierzchołka = BaseY - Height; jeśli chcesz też zmieniać wysokość:
            Height = Math.Abs(BaseY - nominalY);

            Szerokosc = BaseWidth;
            Wysokosc = Height;

            NominalPoints = GeneratePoints();
            ApplyScaleToPoints();
        }

        // ---------------------------------------------------------
        public IShapeDC Clone()
        {
            var clone = new XTriangleShape(
                BaseX1,
                BaseY - Height,
                BaseX1 + BaseWidth,
                BaseY,
                _scaleFactor,
                _orientation);

            clone.ID = this.ID;
            clone.ApexX = this.ApexX;   // ◆ zachowaj przesunięcie wierzchołka

            clone.NominalPoints = this.NominalPoints.Select(p => p.Clone()).ToList();
            clone.BaseX1 = this.BaseX1;
            clone.BaseY = this.BaseY;
            clone.BaseWidth = this.BaseWidth;
            clone.Height = this.Height;
            clone.Szerokosc = this.Szerokosc;
            clone.Wysokosc = this.Wysokosc;
            clone.KsztaltModelu = this.KsztaltModelu;
            clone.Points = this.Points?.Select(p => new XPoint(p.X, p.Y)).ToList() ?? new();

            clone.ApplyScaleToPoints();
            return clone;
        }

        public async Task Draw(Canvas2DContext ctx)
        {
            if (Points == null || Points.Count < 3) return;

            var apex = Points[0];
            var right = Points[1];
            var left = Points[2];

            await ctx.SetStrokeStyleAsync("black");
            await ctx.SetLineWidthAsync(3);

            await ctx.BeginPathAsync();
            await ctx.MoveToAsync(apex.X, apex.Y);
            await ctx.LineToAsync(right.X, right.Y);
            await ctx.LineToAsync(left.X, left.Y);
            await ctx.ClosePathAsync();
            await ctx.StrokeAsync();
        }

        // ---------------------------------------------------------
        // Edytowalne właściwości — dodajemy ApexX
        // ---------------------------------------------------------
        public List<EditableProperty> GetEditableProperties() => new()
        {
            new EditableProperty("Lewa podstawa X: ", () => BaseX1,
                v => { BaseX1 = v; NominalPoints = GeneratePoints(); ApplyScaleToPoints(); Szerokosc = BaseWidth; Wysokosc = Height; },
                NazwaObj, false, false, false, true, true),

            new EditableProperty("Pozycja Y podstawy: ", () => BaseY,
                v => { BaseY = v; NominalPoints = GeneratePoints(); ApplyScaleToPoints(); Szerokosc = BaseWidth; Wysokosc = Height; },
                NazwaObj, false, false, false, true, true),

            new EditableProperty("Szerokość podstawy: ", () => BaseWidth,
                v => { BaseWidth = v; NominalPoints = GeneratePoints(); ApplyScaleToPoints(); Szerokosc = BaseWidth; Wysokosc = Height; },
                NazwaObj, false, false, false, false, true),

            new EditableProperty("Wysokość: ", () => Height,
                v => { Height = v; NominalPoints = GeneratePoints(); ApplyScaleToPoints(); Szerokosc = BaseWidth; Wysokosc = Height; },
                NazwaObj, false, false, false, false, true),

            // ◆ NOWE: pozycja X wierzchołka
            new EditableProperty("Wierzchołek X: ", () => ApexX,
                v => { ApexX = v; NominalPoints = GeneratePoints(); ApplyScaleToPoints(); },
                NazwaObj, false, false, false, false, true)
        };

        // ---------------------------------------------------------
        public void Scale(double factor)
        {
            _scaleFactor = factor;
            ApplyScaleToPoints();
        }

        public void Scale(double scaleX, double scaleY)
        {
            BaseWidth *= scaleX;
            Height *= scaleY;

            // ◆ przy skalowaniu poziomym przesuń też apex proporcjonalnie
            //   (inaczej wierzchołek „ucieka” poza podstawę)
            ApexX = BaseX1 + (ApexX - BaseX1) * scaleX;

            NominalPoints = GeneratePoints();
            ApplyScaleToPoints();

            Szerokosc = BaseWidth;
            Wysokosc = Height;
        }

        public void Move(double offsetX, double offsetY)
        {
            BaseX1 += offsetX;
            BaseY += offsetY;
            ApexX += offsetX;   // ◆ przesuń też wierzchołek

            NominalPoints = GeneratePoints();
            ApplyScaleToPoints();
        }

        public BoundingBox GetBoundingBox()
        {
            var pts = Points != null && Points.Count > 0 ? Points : NominalPoints;
            if (pts == null || pts.Count == 0)
                return new BoundingBox(0, 0, 0, 0, NazwaObj);

            double minX = pts.Min(p => p.X);
            double minY = pts.Min(p => p.Y);
            double maxX = pts.Max(p => p.X);
            double maxY = pts.Max(p => p.Y);

            return new BoundingBox(minX, minY, maxX - minX, maxY - minY, NazwaObj);
        }

        public List<XPoint> GetVertices() => NominalPoints.Select(p => p.Clone()).ToList();

        public List<(XPoint Start, XPoint End)> GetEdges()
        {
            var v = NominalPoints;
            return new List<(XPoint, XPoint)>
            {
                (v[0].Clone(), v[1].Clone()),
                (v[1].Clone(), v[2].Clone()),
                (v[2].Clone(), v[0].Clone())
            };
        }

        public void Transform(double scale, double offsetX, double offsetY)
        {
            Scale(scale);
            Move(offsetX, offsetY);
        }

        public void Transform(double scaleX, double scaleY, double offsetX, double offsetY)
        {
            Scale(scaleX, scaleY);
            Move(offsetX, offsetY);
        }

        public void TransformObrys(double scaleX, double scaleY, double offsetX, double offsetY)
        {
            Transform(scaleX, scaleY, offsetX, offsetY);
        }

        public List<XPoint> GetPoints() => Points.Select(p => p.Clone()).ToList();
        public List<XPoint> GetNominalPoints() => NominalPoints.Select(p => p.Clone()).ToList();

        public enum TriangleOrientation
        {
            Normal,
            Left,
            Right
        }

        public List<ContourSegment> GetContourSegments()
        {
            var segments = new List<ContourSegment>();
            var pts = NominalPoints;
            if (pts == null || pts.Count < 3) return segments;

            for (int i = 0; i < pts.Count; i++)
            {
                var start = pts[i];
                var end = pts[(i + 1) % pts.Count];
                segments.Add(new ContourSegment(start.Clone(), end.Clone()));
            }
            return segments;
        }

        private XPoint CalculateCentroid(List<XPoint> pts)
        {
            double cx = 0, cy = 0;
            foreach (var p in pts) { cx += p.X; cy += p.Y; }
            return new XPoint(cx / pts.Count, cy / pts.Count);
        }
    }
}