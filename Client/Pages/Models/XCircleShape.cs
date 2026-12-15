using Blazor.Extensions.Canvas.Canvas2D;
using GEORGE.Client.Pages.KonfiguratorOkien;
using GEORGE.Shared.ViewModels;

namespace GEORGE.Client.Pages.Models
{
    // 🟢 KLASA KOŁA
    /// <summary>
    /// Reprezentuje kształt okręgu z pełną obsługą transformacji
    /// </summary>
    public class XCircleShape : IShapeDC
    {
        private double _x;
        private double _y;
        private double _radius;
        private double _radiusX;
        private double _radiusY;
        private double _scaleFactor = 1.0;
        private List<XPoint> _points = new List<XPoint>();
        public List<XPoint> NominalPoints { get; set; } = new();
        public List<XPoint> GetPoints() => new List<XPoint>(_points);
        public List<XPoint> GetNominalPoints() =>
           NominalPoints.Select(p => p.Clone()).ToList();

        public string? KsztaltModelu { get; set; } = "XCircleShape";

        public List<ContourSegment> ContourSegments => GetContourSegments();

        public int _iloscElementowLuki = 8; // liczba punktów generowanych na łuku dla spójności
        public int IloscElementowLuki
        {
            get => _iloscElementowLuki;
            set
            {
                _iloscElementowLuki = Math.Max(3, value); // min 3
                UpdateCirclePoints(); // 🔥 KLUCZOWE
            }
        }

        public double X
        {
            get => _x;
            set
            {
                _x = value;
                UpdateCirclePoints();
            }
        }

        public double Y
        {
            get => _y;
            set
            {
                _y = value;
                UpdateCirclePoints();
            }
        }

        public double Radius
        {
            get => _radius;
            set
            {
                _radius = value;
                UpdateCirclePoints();
            }
        }

        public string NazwaObj { get; set; } = "Okrąg";

        public double RadiusX
        {
            get => _radiusX;
            set
            {
                _radiusX = value;
                UpdateCirclePoints();
            }
        }

        public double RadiusY
        {
            get => _radiusY;
            set
            {
                _radiusY = value;
                UpdateCirclePoints();
            }
        }

        public double Szerokosc
        {
            get => RadiusX * 2;
            set => RadiusX = value / 2;
        }

        public double Wysokosc
        {
            get => RadiusY * 2;
            set => RadiusY = value / 2;
        }

        public List<XPoint> Points
        {
            get => _points;
            set
            {
                if (value != null && value.Count >= 2)
                {
                    _points = new List<XPoint>(value);
                    _x = _points[0].X;
                    _y = _points[0].Y;
                    _radius = CalculateDistance(_points[0], _points[1]);
                    UpdateCirclePoints();

                    NominalPoints = _points.Select(p => p.Clone()).ToList();
                }
            }
        }

        public string ID { get; set; } = Guid.NewGuid().ToString();

        public XCircleShape() { }

        public XCircleShape(double x, double y, double radius, double scaleFactor = 1.0)
        {
            _x = x;
            _y = y;
            _radius = radius;
            _scaleFactor = scaleFactor;
            UpdateCirclePoints();
        }

        public IShapeDC Clone()
        {
            return new XCircleShape
            {
                ID = this.ID,
                Szerokosc = this.Szerokosc,
                Wysokosc = this.Wysokosc,
                KsztaltModelu = this.KsztaltModelu,
                Points = this.Points?.Select(p => new XPoint(p.X, p.Y)).ToList() ?? new(),
                NominalPoints = this.NominalPoints?.Select(p => new XPoint(p.X, p.Y)).ToList() ?? new(),

                // ⭐ Właściwości podklasy
                X = this.X,
                Y = this.Y,
                Radius = this.Radius,
                IloscElementowLuki = this.IloscElementowLuki,
            };
        }

        public async Task Draw(Canvas2DContext ctx)
        {
            await ctx.SetStrokeStyleAsync("black");
            await ctx.SetLineWidthAsync(3);

            await ctx.BeginPathAsync();
            await ctx.ArcAsync(X, Y, Radius, 0, 2 * Math.PI);
            await ctx.StrokeAsync();
        }

        private async Task Draw(Canvas2DContext ctx, List<ContourSegment> segments)
        {
            if (segments.Count == 0) return;

            await ctx.BeginPathAsync();
            await ctx.MoveToAsync(segments[0].Start.X, segments[0].Start.Y);

            foreach (var s in segments)
            {
                if (s.Type == SegmentType.Line)
                {
                    await ctx.LineToAsync(s.End.X, s.End.Y);
                }
                else if (s.Type == SegmentType.Arc)
                {
                    double startAngle =
                        Math.Atan2(s.Start.Y - s.Center.Value.Y, s.Start.X - s.Center.Value.X);

                    double endAngle =
                        Math.Atan2(s.End.Y - s.Center.Value.Y, s.End.X - s.Center.Value.X);

                    await ctx.ArcAsync(
                        s.Center.Value.X,
                        s.Center.Value.Y,
                        s.Radius,
                        startAngle,
                        endAngle,
                        !s.CounterClockwise
                    );
                }
            }

            await ctx.ClosePathAsync();
            await ctx.StrokeAsync();
        }

        public List<EditableProperty> GetEditableProperties() => new()
        {
            new EditableProperty("X: ", () => X, v => X = v, NazwaObj, true, true, false, true),
            new EditableProperty("Y: ", () => Y, v => Y = v, NazwaObj, true, true,false, true),
            new EditableProperty("Średnica okna : ", () => Radius * 2, v => { Szerokosc = v ; Wysokosc = v; }, NazwaObj, true, false, false, false, true),
            new EditableProperty("Promień Okna: ", () => Radius, v => Radius = v, NazwaObj, false, false, false, false, true),
            new EditableProperty("Podział na elementy: ", () => IloscElementowLuki, v => IloscElementowLuki = (int)v, NazwaObj),
            new EditableProperty("Skala: ", () => _scaleFactor, v => _scaleFactor = v, NazwaObj, true, false, false, true)
        };

        public void Scale(double factor)
        {
            Radius *= factor;
            _scaleFactor *= factor;
        }

        public void Move(double offsetX, double offsetY)
        {
            X += offsetX;
            Y += offsetY;
        }

        public BoundingBox GetBoundingBox()
        {
            return new BoundingBox(
                X - Radius,
                Y - Radius,
                Radius * 2,
                Radius * 2,
                NazwaObj
            );
        }

        public void Transform(double scale, double offsetX, double offsetY)
        {
            X = (X * scale) + offsetX;
            Y = (Y * scale) + offsetY;
            Radius *= scale;
            _scaleFactor *= scale;
        }

        public void TransformObrys(double scaleX, double scaleY, double offsetX, double offsetY)
        {
            Transform(scaleX, scaleY, offsetX, offsetY);
        }

        public void Transform(
            double scaleX,
            double scaleY,
            double offsetX,
            double offsetY)
        {
            // Zapamiętaj środek przed transformacją
            double oldX = X;
            double oldY = Y;
            double oldRadius = Radius;

            // Transformacja środka
            _x = oldX * scaleX + offsetX;
            _y = oldY * scaleY + offsetY;

            // Zachowanie okręgu – średnia skala osi
            double avgScale = (Math.Abs(scaleX) + Math.Abs(scaleY)) / 2.0;

            _radius = oldRadius * avgScale;
            _scaleFactor *= avgScale;

            // Odśwież punkty okręgu
            UpdateCirclePoints();
        }


        public void UpdatePoints(List<XPoint> newPoints)
        {
            if (newPoints != null && newPoints.Count >= 2)
            {
                _points = new List<XPoint>(newPoints);
                X = _points[0].X;
                Y = _points[0].Y;
                Radius = CalculateDistance(_points[0], _points[1]);
            }
        }

        private void UpdateCirclePoints()
        {
            _points = GenerateCirclePoints(IloscElementowLuki);
        }

        private List<XPoint> GenerateCirclePoints(int segments = 32)
        {
            var points = new List<XPoint>();

            for (int i = 0; i < segments; i++)
            {
                double angle = 2 * Math.PI * i / segments;

                points.Add(new XPoint(
                    X + RadiusX * Math.Cos(angle),
                    Y + RadiusY * Math.Sin(angle)
                ));
            }

            return points;
        }

        private double CalculateDistance(XPoint p1, XPoint p2)
        {
            double dx = p2.X - p1.X;
            double dy = p2.Y - p1.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }
        public List<ContourSegment> GetContourSegments()
        {
            if (NominalPoints == null || NominalPoints.Count < 2)
                return new List<ContourSegment>();

            var center = NominalPoints.First();
            double radius = Radius;

            // Tworzymy segment łuku obejmujący cały okrąg
            return new List<ContourSegment>
            {
                new ContourSegment(
                    start: new XPoint(center.X + radius, center.Y),
                    end: new XPoint(center.X + radius, center.Y), // koniec = start dla pełnego łuku
                    center: center.Clone(),
                    radius: radius,
                    counterClockwise: false
                )
                {
                    Type = SegmentType.Arc
                }
            };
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
