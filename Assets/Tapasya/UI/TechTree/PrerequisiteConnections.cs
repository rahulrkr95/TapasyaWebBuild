using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.TechTree
{
    public sealed class PrerequisiteConnections : VisualElement
    {
        public readonly Dictionary<string, UpgradeNode> Nodes = new Dictionary<string, UpgradeNode>();
        public Color Tint = new Color(.48f, .78f, .9f);
        public PrerequisiteConnections()
        {
            AddToClassList("connections"); pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }
        private void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            painter.strokeColor = Tint; painter.lineWidth = 2;
            foreach (var target in Nodes.Values)
                foreach (var id in target.Data.prerequisiteIds)
                {
                    if (!Nodes.TryGetValue(id, out var source)) continue;
                    var a = this.WorldToLocal(new Vector2(source.worldBound.center.x, source.worldBound.yMax));
                    var b = this.WorldToLocal(new Vector2(target.worldBound.center.x, target.worldBound.yMin));
                    if (float.IsNaN(a.x) || float.IsNaN(b.y)) continue;
                    float middle = (a.y + b.y) * .5f;
                    painter.BeginPath(); painter.MoveTo(a);
                    painter.LineTo(new Vector2(a.x, middle)); painter.LineTo(new Vector2(b.x, middle));
                    painter.LineTo(b); painter.Stroke();
                    painter.BeginPath(); painter.MoveTo(b + new Vector2(-4, -6)); painter.LineTo(b);
                    painter.LineTo(b + new Vector2(4, -6)); painter.Stroke();
                }
        }
    }
}
