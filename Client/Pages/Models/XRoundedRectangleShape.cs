using Blazor.Extensions.Canvas.Canvas2D;
using GEORGE.Client.Pages.KonfiguratorOkien;
using GEORGE.Shared.ViewModels;

namespace GEORGE.Client.Pages.Models
{
    public class XRoundedRectangleShape : IShapeDC
    {
        public string ID { get; set; } = Guid.NewGuid().ToString();

        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double Radius { get; set; }
        public string NazwaObj { get; set; } = "Prostokąt z zaokrąglonymi górnymi naroż.";
        public int _iloscElementowLuki = 1; // liczba punktów generowanych na łuku dla spójności

        public string? KsztaltModelu { get; set; } = "XRoundedRectangleShape";
        public int IloscElementowLuki
        {
            get => _iloscElementowLuki;
            set
            {
                _iloscElementowLuki = Math.Max(1, value); // min 1
                GeneratePoints(); // 🔥 KLUCZOWE
            }
        }

        private double _scaleFactor = 1.0;

        public double Szerokosc { get; set; }
        public double Wysokosc { get; set; }

        // Punkty robocze
        public List<XPoint> Points { get; set; } = new();

        // Punkty nominalne (geometria pierwotna)
        public List<XPoint> NominalPoints { get; set; } = new();

        public List<XPoint> GetPoints() => Points;
        public List<XPoint> GetNominalPoints() =>
            NominalPoints.Select(p => new XPoint(p.X, p.Y)).ToList();

        public List<ContourSegment> ContourSegments => GetContourSegments();

        public XRoundedRectangleShape(
            double x, double y, double width, double height, double radius, double scaleFactor)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Radius = radius;
            _scaleFactor = scaleFactor;

            Points = GeneratePoints();
            NominalPoints = Points.Select(p => new XPoint(p.X, p.Y)).ToList();

            Szerokosc = Width;
            Wysokosc = Height;
        }

        // --------------------------------------------------------------------
        // GENEROWANIE PUNKTÓW
        // --------------------------------------------------------------------
        private List<XPoint> GeneratePoints()
        {
            double r = Math.Min(Radius, Math.Min(Width, Height) / 2);

            return new List<XPoint>
            {
                new(X + r, Y),                  // start łuku lewego górnego
                new(X + Width - r, Y),          // przed prawym łukiem
                new(X + Width, Y),              // węzeł łuku prawego
                new(X + Width, Y + Height),
                new(X, Y + Height),
                new(X, Y),                      // węzeł łuku lewego
                new(X + r, Y)                   // domknięcie
            };
        }

        public List<(XPoint Start, XPoint End)> GetEdges()
        {
            var v = GetVertices();
            var edges = new List<(XPoint, XPoint)>();
            for (int i = 0; i < v.Count - 1; i++)
                edges.Add((v[i], v[i + 1]));
            edges.Add((v[^1], v[0]));
            return edges;
        }

        // --------------------------------------------------------------------
        // UPDATE POINTS (np. po edycji użytkownika)
        // --------------------------------------------------------------------
        public void UpdatePoints(List<XPoint> newPoints)
        {
            if (newPoints == null || newPoints.Count == 0)
                return;

            Points = newPoints;

            double minX = newPoints.Min(p => p.X);
            double maxX = newPoints.Max(p => p.X);
            double minY = newPoints.Min(p => p.Y);
            double maxY = newPoints.Max(p => p.Y);

            X = minX;
            Y = minY;
            Width = maxX - minX;
            Height = maxY - minY;

            Szerokosc = Width;
            Wysokosc = Height;

            double maxR = Math.Min(Width, Height) / 2;
            Radius = Math.Min(Radius, maxR);

            Points = GeneratePoints();
        }

        // --------------------------------------------------------------------
        // KLONOWANIE
        // --------------------------------------------------------------------
        public IShapeDC Clone()
        {
            var c = new XRoundedRectangleShape(X, Y, Width, Height, Radius, _scaleFactor);
            c.ID = this.ID;
            c.Szerokosc = this.Szerokosc;
            c.Wysokosc = this.Wysokosc;
            c.KsztaltModelu = this.KsztaltModelu;
            c.Points = this.Points?.Select(p => new XPoint(p.X, p.Y)).ToList() ?? new();
            c.NominalPoints = this.NominalPoints?.Select(p => new XPoint(p.X, p.Y)).ToList() ?? new();
            c.IloscElementowLuki = this.IloscElementowLuki;
            c.X = this.X;
            c.Y = this.Y;
            return c;
        }

        public List<XPoint> GetVertices() => GenerateOutlineDoubleArc();

        private List<XPoint> GenerateOutlineDoubleArc()
        {
            var outline = new List<XPoint>();

            double leftX = X;
            double rightX = X + Width;
            double topY = Y;
            double bottomY = Y + Height;

            double r = Math.Min(Radius, Math.Min(Width, Height) / 2);

            int segments = IloscElementowLuki;

            // start
            outline.Add(new XPoint(leftX + r, topY));

            // górna linia
            outline.Add(new XPoint(rightX - r, topY));

            // prawy łuk
            double cx = rightX - r;
            double cy = topY + r;

            for (int i = 0; i <= segments; i++)
            {
                double t = i / (double)segments;
                double angle = -Math.PI / 2 + t * (Math.PI / 2);

                double x = cx + r * Math.Cos(angle);
                double y = cy + r * Math.Sin(angle);

                outline.Add(new XPoint(x, y));
            }

            // prawa linia
            outline.Add(new XPoint(rightX, bottomY));

            // dolna linia
            outline.Add(new XPoint(leftX, bottomY));

            // lewy łuk
            cx = leftX + r;
            cy = topY + r;

            for (int i = 0; i <= segments; i++)
            {
                double t = i / (double)segments;
                double angle = Math.PI + t * (Math.PI / 2);

                double x = cx + r * Math.Cos(angle);
                double y = cy + r * Math.Sin(angle);

                outline.Add(new XPoint(x, y));
            }

            // outline.Reverse();

            for (int i = 0; i < outline.Count; i++)
            {
                var p = outline[i];
                outline[i] = new XPoint(Math.Round(p.X, 4), Math.Round(p.Y, 4));
            }

            return outline;
        }

        // --------------------------------------------------------------------
        // RYSOWANIE
        // --------------------------------------------------------------------
        public async Task Draw(Canvas2DContext ctx)
        {
            await ctx.SetStrokeStyleAsync("black");
            await ctx.SetLineWidthAsync(3);

            double r = Math.Min(Radius, Math.Min(Width, Height) / 2);

            await ctx.BeginPathAsync();
            await ctx.MoveToAsync(X + r, Y);

            await ctx.LineToAsync(X + Width - r, Y);
            await ctx.ArcToAsync(X + Width, Y, X + Width, Y + r, r);

            await ctx.LineToAsync(X + Width, Y + Height);
            await ctx.LineToAsync(X, Y + Height);

            await ctx.LineToAsync(X, Y + r);
            await ctx.ArcToAsync(X, Y, X + r, Y, r);

            await ctx.ClosePathAsync();
            await ctx.StrokeAsync();
        }

        // --------------------------------------------------------------------
        // WŁAŚCIWOŚCI EDYTOWALNE
        // --------------------------------------------------------------------
        public List<EditableProperty> GetEditableProperties() => new()
        {
            new("X", () => X, v => { X = v; Points = GeneratePoints(); }, NazwaObj, true, true, false, true),
            new("Y", () => Y, v => { Y = v; Points = GeneratePoints(); }, NazwaObj, true, true, false, true),
            new("Szerokość", () => Width, v => { Width = v; Points = GeneratePoints(); }, NazwaObj, false, false, false, false, true),
            new("Wysokość", () => Height, v => { Height = v; Points = GeneratePoints(); }, NazwaObj, false, false, false, false, true),
            new("Promień górnych naroży", () => Radius, v =>
            {
                double maxR = Math.Min(Width, Height) / 2;
                Radius = Math.Min(v, maxR);
                Points = GeneratePoints();
            }, NazwaObj, false, false, false, false, true),
            new("Podział na elementy: ", () => IloscElementowLuki, v => IloscElementowLuki = (int)v, NazwaObj),
        };

        // --------------------------------------------------------------------
        // TRANSFORMACJE
        // --------------------------------------------------------------------
        public void Scale(double factor)
        {
            Width *= factor;
            Height *= factor;
            Radius *= factor;

            Szerokosc = Width;
            Wysokosc = Height;

            Points = GeneratePoints();
        }

        public void Move(double offsetX, double offsetY)
        {
            X += offsetX;
            Y += offsetY;
            Points = GeneratePoints();
        }

        public void Transform(double scale, double offsetX, double offsetY)
        {
            X = X * scale + offsetX;
            Y = Y * scale + offsetY;
            Width *= scale;
            Height *= scale;
            Radius *= scale;
            Points = GeneratePoints();
        }

        public void Transform(double scaleX, double scaleY, double offsetX, double offsetY)
        {
            X = X * scaleX + offsetX;
            Y = Y * scaleY + offsetY;
            Width *= scaleX;
            Height *= scaleY;
            Radius *= (scaleX + scaleY) / 2.0;
            Points = GeneratePoints();
        }

        public void TransformObrys(double scaleX, double scaleY, double offsetX, double offsetY)
        {
            X = X * scaleX + offsetX;
            Y = Y * scaleY + offsetY;
            Width *= scaleX;
            Height *= scaleY;
            //Radius *= (scaleX + scaleY) / 2.0;
            Points = GeneratePoints();
        }

        // --------------------------------------------------------------------
        // BOUNDING BOX
        // --------------------------------------------------------------------
        public BoundingBox GetBoundingBox()
            => new BoundingBox(X, Y, Width, Height, NazwaObj);

        public List<ContourSegment> GetContourSegments()
        {
            return GenerateContourSegments();
        }
        private List<ContourSegment> GenerateContourSegments()
        {
            var segments = new List<ContourSegment>();

            double leftX = X;
            double rightX = X + Width;
            double topY = Y;
            double bottomY = Y + Height;

            double r = Math.Min(Radius, Math.Min(Width, Height) / 2);

            int arcSegments = Math.Max(1, IloscElementowLuki);

            // ===== GÓRNA LINIA =====

            var topLeft = new XPoint(leftX + r, topY);
            var topRight = new XPoint(rightX - r, topY);

            segments.Add(new ContourSegment(topLeft, topRight));

            // ===== PRAWY ŁUK =====

            var rightCenter = new XPoint(rightX - r, topY + r);

            XPoint prev = topRight;

            for (int i = 1; i <= arcSegments; i++)
            {
                double t = i / (double)arcSegments;

                double angle =
                    -Math.PI / 2 +
                    t * (Math.PI / 2);

                var next = new XPoint(
                    rightCenter.X + r * Math.Cos(angle),
                    rightCenter.Y + r * Math.Sin(angle));

                segments.Add(new ContourSegment(
                    prev,
                    next,
                    rightCenter,
                    r,
                    false));

                prev = next;
            }

            // ===== PRAWA ŚCIANA =====

            var bottomRight = new XPoint(rightX, bottomY);

            segments.Add(new ContourSegment(prev, bottomRight));

            // ===== DÓŁ =====

            var bottomLeft = new XPoint(leftX, bottomY);

            segments.Add(new ContourSegment(bottomRight, bottomLeft));

            // ===== LEWA ŚCIANA =====

            var leftArcStart = new XPoint(leftX, topY + r);

            segments.Add(new ContourSegment(bottomLeft, leftArcStart));

            // ===== LEWY ŁUK =====

            var leftCenter = new XPoint(leftX + r, topY + r);

            prev = leftArcStart;

            for (int i = 1; i <= arcSegments; i++)
            {
                double t = i / (double)arcSegments;

                double angle =
                    Math.PI +
                    t * (Math.PI / 2);

                var next = new XPoint(
                    leftCenter.X + r * Math.Cos(angle),
                    leftCenter.Y + r * Math.Sin(angle));

                segments.Add(new ContourSegment(
                    prev,
                    next,
                    leftCenter,
                    r,
                    true));

                prev = next;
            }

            return segments;
        }

        private XPoint CalculateCentroid(List<XPoint> pts)
        {
            double cx = 0;
            double cy = 0;

            foreach (var p in pts)
            {
                cx += p.X;
                cy += p.Y;
            }

            return new XPoint(cx / pts.Count, cy / pts.Count);
        }
    }
}
