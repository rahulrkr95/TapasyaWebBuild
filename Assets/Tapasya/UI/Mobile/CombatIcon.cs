using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.UI
{
    [UxmlElement]
    public partial class CombatIcon : VisualElement
    {
        private static readonly Vector2[] Shape0 = { new Vector2(21,49), new Vector2(39,16) };
        private static readonly Vector2[] Shape1 = { new Vector2(35,18),new Vector2(43,17),new Vector2(50,23),new Vector2(47,35),new Vector2(37,29),new Vector2(32,26) };
        private static readonly Vector2[] Shape2 = { new Vector2(35,18),new Vector2(24,12),new Vector2(16,20),new Vector2(20,31),new Vector2(32,26) };
        private static readonly Vector2[] Shape3 = { new Vector2(14,44),new Vector2(22,45) };
        private static readonly Vector2[] Shape4 = { new Vector2(32,13),new Vector2(47,19),new Vector2(45,37),new Vector2(32,51),new Vector2(19,37),new Vector2(17,19),new Vector2(32,13) };
        private static readonly Vector2[] Shape5 = { new Vector2(32,22),new Vector2(39,32),new Vector2(32,42),new Vector2(25,32) };
        private static readonly Vector2[] Shape6 = { new Vector2(39,14),new Vector2(49,16),new Vector2(45,27) };
        private static readonly Vector2[] Shape7 = { new Vector2(22,34),new Vector2(32,26),new Vector2(41,36) };
        private static readonly Vector2[] Shape8 = { new Vector2(32,45),new Vector2(32,17) };
        private static readonly Vector2[] Shape9 = { new Vector2(20,29),new Vector2(32,17),new Vector2(44,29) };
        private static readonly Vector2[] Shape10 = { new Vector2(19,49),new Vector2(45,49) };
        private static readonly Vector2[] Shape11 = { new Vector2(31,17),new Vector2(41,20),new Vector2(37,34),new Vector2(48,40),new Vector2(46,46),new Vector2(29,41),new Vector2(26,33) };
        private static readonly Vector2[] Shape12 = { new Vector2(14,25),new Vector2(25,25) };
        private static readonly Vector2[] Shape13 = { new Vector2(11,34),new Vector2(22,34) };
        private static readonly Vector2[] Shape14 = { new Vector2(14,43),new Vector2(23,43) };
        private string symbol = "axe";
        private float progress;
        private bool showRing = true;
        [UxmlAttribute] public bool ShowRing { get => showRing; set { showRing = value; MarkDirtyRepaint(); } }
        [UxmlAttribute] public string Symbol { get => symbol; set { symbol = value; MarkDirtyRepaint(); } }
        public float Progress { get => progress; set { if (Mathf.Abs(progress - value) < .005f) return; progress = Mathf.Clamp01(value); MarkDirtyRepaint(); } }
        public CombatIcon() { pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        private void Draw(MeshGenerationContext context)
        {
            if (contentRect.width < 1) return;
            var p = context.painter2D; float scale = Mathf.Min(contentRect.width, contentRect.height) / 64;
            Vector2 V(float x, float y) => new Vector2(x * scale, y * scale);
            void Path(bool fill, Vector2[] points)
            { p.BeginPath(); p.MoveTo(points[0] * scale); for (int i = 1; i < points.Length; i++) p.LineTo(points[i] * scale); if (fill) { p.ClosePath(); p.Fill(); } else p.Stroke(); }
            p.strokeColor = new Color(.91f, .72f, .40f); p.fillColor = new Color(.91f, .72f, .40f); p.lineWidth = 2 * scale;
            if (showRing) { p.BeginPath(); p.Arc(V(32, 32), 29 * scale, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke(); }
            if (progress > 0) { p.strokeColor = new Color(1, .9f, .6f); p.lineWidth = 3.5f * scale; p.BeginPath(); p.Arc(V(32,32), 29 * scale, Angle.Degrees(-90), Angle.Degrees(-90 + 360 * progress)); p.Stroke(); }
            p.strokeColor = new Color(.98f, .86f, .62f); p.lineWidth = 3 * scale;
            if (symbol == "axe" || symbol == "heavy")
            {
                Path(false, Shape0);
                Path(true, Shape1);
                if (symbol == "heavy") { Path(true, Shape2); Path(false, Shape3); }
            }
            else if (symbol == "fist")
            {
                p.BeginPath(); p.MoveTo(V(20, 46)); p.LineTo(V(16, 32));
                p.LineTo(V(16, 23)); p.BezierCurveTo(V(16, 18), V(23, 18), V(23, 23));
                p.LineTo(V(23, 17)); p.BezierCurveTo(V(23, 12), V(30, 12), V(30, 17));
                p.LineTo(V(30, 15)); p.BezierCurveTo(V(30, 11), V(37, 11), V(37, 16));
                p.LineTo(V(37, 20)); p.BezierCurveTo(V(37, 15), V(44, 15), V(44, 21));
                p.LineTo(V(44, 29)); p.LineTo(V(48, 27));
                p.BezierCurveTo(V(53, 26), V(53, 33), V(48, 38));
                p.LineTo(V(42, 46)); p.LineTo(V(42, 51)); p.LineTo(V(22, 51));
                p.ClosePath(); p.Stroke();
                p.BeginPath(); p.MoveTo(V(23, 23)); p.LineTo(V(23, 30));
                p.MoveTo(V(30, 21)); p.LineTo(V(30, 29));
                p.MoveTo(V(37, 22)); p.LineTo(V(37, 29));
                p.MoveTo(V(23, 36)); p.LineTo(V(39, 36)); p.Stroke();
            }
            else if (symbol == "cast")
            {
                p.BeginPath(); p.Arc(V(32, 31), 10 * scale, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                p.BeginPath(); p.Arc(V(32, 31), 3 * scale, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                p.BeginPath(); p.MoveTo(V(18, 45));
                p.BezierCurveTo(V(24, 51), V(40, 51), V(46, 45)); p.Stroke();
                p.lineWidth = 2 * scale;
                p.BeginPath();
                p.MoveTo(V(32, 12)); p.LineTo(V(32, 17));
                p.MoveTo(V(13, 31)); p.LineTo(V(18, 31));
                p.MoveTo(V(46, 31)); p.LineTo(V(51, 31));
                p.MoveTo(V(19, 18)); p.LineTo(V(23, 22));
                p.MoveTo(V(41, 22)); p.LineTo(V(45, 18)); p.Stroke();
                p.BeginPath(); p.MoveTo(V(47, 9)); p.LineTo(V(49, 14));
                p.LineTo(V(54, 16)); p.LineTo(V(49, 18)); p.LineTo(V(47, 23));
                p.LineTo(V(45, 18)); p.LineTo(V(40, 16)); p.LineTo(V(45, 14));
                p.ClosePath(); p.Fill();
            }
            else if (symbol == "pause")
            {
                p.BeginPath();
                p.MoveTo(V(25, 19)); p.LineTo(V(25, 45));
                p.MoveTo(V(39, 19)); p.LineTo(V(39, 45));
                p.Stroke();
            }
            else if (symbol == "target")
            {
                p.BeginPath(); p.Arc(V(32, 32), 15 * scale, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                p.BeginPath();
                p.MoveTo(V(32, 10)); p.LineTo(V(32, 23));
                p.MoveTo(V(32, 41)); p.LineTo(V(32, 54));
                p.MoveTo(V(10, 32)); p.LineTo(V(23, 32));
                p.MoveTo(V(41, 32)); p.LineTo(V(54, 32)); p.Stroke();
                p.BeginPath(); p.Arc(V(32, 32), 3 * scale, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            }
            else if (symbol == "pickup")
            {
                p.BeginPath(); p.MoveTo(V(26, 16)); p.LineTo(V(38, 14));
                p.LineTo(V(44, 23)); p.LineTo(V(38, 31)); p.LineTo(V(26, 30));
                p.LineTo(V(22, 23)); p.ClosePath(); p.Stroke();
                p.BeginPath(); p.MoveTo(V(14, 40)); p.LineTo(V(22, 33));
                p.LineTo(V(30, 38)); p.LineTo(V(40, 38));
                p.BezierCurveTo(V(44, 38), V(44, 42), V(40, 43));
                p.LineTo(V(30, 44)); p.Stroke();
                p.BeginPath(); p.MoveTo(V(18, 47)); p.LineTo(V(29, 51));
                p.LineTo(V(42, 47)); p.LineTo(V(51, 36));
                p.BezierCurveTo(V(53, 33), V(49, 31), V(47, 34));
                p.LineTo(V(41, 39)); p.Stroke();
                p.BeginPath(); p.MoveTo(V(11, 40)); p.LineTo(V(18, 49)); p.Stroke();
            }
            else if (symbol == "throw")
            {
                p.BeginPath(); p.MoveTo(V(12, 45)); p.LineTo(V(23, 38)); p.LineTo(V(33, 41)); p.LineTo(V(40, 35)); p.Stroke();
                p.BeginPath(); p.MoveTo(V(17, 32)); p.BezierCurveTo(V(29, 13), V(43, 13), V(51, 25)); p.Stroke();
                p.BeginPath(); p.MoveTo(V(43, 23)); p.LineTo(V(51, 25)); p.LineTo(V(50, 17)); p.Stroke();
                p.BeginPath(); p.MoveTo(V(26, 29)); p.LineTo(V(33, 26)); p.LineTo(V(39, 31)); p.LineTo(V(35, 37)); p.LineTo(V(28, 36)); p.ClosePath(); p.Fill();
            }
            else if (symbol == "shield")
            { Path(false, Shape4); Path(true, Shape5); }
            else if (symbol == "roll")
            { p.BeginPath(); p.Arc(V(32,32),15*scale,Angle.Degrees(30),Angle.Degrees(315)); p.Stroke(); Path(true, Shape6); Path(false, Shape7); }
            else if (symbol == "jump")
            { Path(false, Shape8); Path(false, Shape9); Path(false, Shape10); }
            else if (symbol == "sprint")
            { Path(true, Shape11); Path(false, Shape12); Path(false, Shape13); Path(false, Shape14); }
            else if (symbol == "bow" || symbol == "bow-fire")
            {
                p.BeginPath(); p.MoveTo(V(22, 12)); p.BezierCurveTo(V(44, 20), V(44, 44), V(22, 52)); p.Stroke();
                p.lineWidth = 1.5f * scale;
                p.BeginPath(); p.MoveTo(V(22, 12)); p.LineTo(V(13, 32)); p.LineTo(V(22, 52)); p.Stroke();
                p.lineWidth = 2.5f * scale;
                p.BeginPath(); p.MoveTo(V(10, 32)); p.LineTo(V(51, 32)); p.Stroke();
                p.BeginPath(); p.MoveTo(V(52, 32)); p.LineTo(V(44, 26)); p.LineTo(V(44, 38)); p.ClosePath(); p.Fill();
                p.BeginPath(); p.MoveTo(V(17, 32)); p.LineTo(V(11, 26)); p.MoveTo(V(17, 32)); p.LineTo(V(11, 38)); p.Stroke();
                if (symbol == "bow-fire")
                {
                    p.fillColor = new Color(1, .4f, .08f);
                    p.BeginPath(); p.MoveTo(V(47, 30));
                    p.BezierCurveTo(V(36, 25), V(47, 19), V(45, 12));
                    p.BezierCurveTo(V(57, 23), V(54, 28), V(47, 30)); p.ClosePath(); p.Fill();
                }
            }
        }
    }
}
