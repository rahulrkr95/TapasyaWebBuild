using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tapasya.UI
{
    // One retained drawing surface: no particle objects or per-frame layout changes.
    internal sealed class MainMenuAtmosphere : VisualElement, IDisposable
    {
        private readonly IVisualElementScheduledItem animation;
        private readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        private readonly VisualElement brand, navigation;
        private bool entered;

        public MainMenuAtmosphere(VisualElement screen)
        {
            name = "homeAtmosphere";
            pickingMode = PickingMode.Ignore;
            AddToClassList("home-atmosphere");
            screen.Insert(2, this);
            brand = screen.Q(className: "brand");
            navigation = screen.Q("homeContent");
            generateVisualContent += Draw;
            animation = schedule.Execute(Tick).Every(33);
        }

        private void Tick()
        {
            if (panel == null) return;
            if (!entered)
            {
                float t = (float)clock.Elapsed.TotalSeconds;
                Reveal(brand, Mathf.Clamp01(t / 1.3f));
                Reveal(navigation, Mathf.Clamp01((t - .25f) / 1.1f));
                entered = t >= 1.4f;
            }
            MarkDirtyRepaint();
        }

        private static void Reveal(VisualElement element, float progress)
        {
            if (element == null) return;
            float eased = 1 - Mathf.Pow(1 - progress, 3);
            element.style.opacity = eased;
            element.style.translate = new Translate(0, (1 - eased) * 18);
        }

        private void Draw(MeshGenerationContext context)
        {
            float w = contentRect.width, h = contentRect.height;
            if (w <= 0 || h <= 0) return;
            float t = (float)clock.Elapsed.TotalSeconds;
            var painter = context.painter2D;
            // Match the background's scale-and-crop, keeping the halo anchored to the artwork.
            float scale = Mathf.Max(w / 1672f, h / 941f);
            Vector2 origin = new Vector2((w - 1672 * scale) * .5f, (h - 941 * scale) * .5f);
            Vector2 center = origin + new Vector2(1345, 283) * scale;
            float radius = 110 * scale;
            float breath = .7f + .3f * Mathf.Sin(t * .6f);
            for (int ring = 0; ring < 2; ring++)
            {
                float r = radius + ring * 12 * scale;
                painter.strokeColor = new Color(1, .77f, .37f, (.23f - ring * .08f) * breath);
                painter.lineWidth = Mathf.Max(.7f, scale);
                painter.BeginPath();
                painter.Arc(center, r, 0, 360);
                painter.Stroke();
            }
            for (int i = 0; i < 36; i++)
            {
                float angle = i * Mathf.PI * 2 / 36 + t * .025f;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                painter.strokeColor = new Color(1, .8f, .42f, i % 3 == 0 ? .55f : .23f);
                painter.BeginPath();
                painter.MoveTo(center + direction * (radius + 17 * scale));
                painter.LineTo(center + direction * (radius + (i % 3 == 0 ? 27 : 21) * scale));
                painter.Stroke();
            }
            for (int i = 0; i < 42; i++)
            {
                float seed = Mathf.Repeat(i * .618034f, 1);
                float life = Mathf.Repeat(t * (.055f + seed * .035f) + i * .137f, 1);
                float x = .56f + seed * .32f + Mathf.Sin(t * .45f + i * 2.4f) * .018f;
                Vector2 point = origin + new Vector2(x * 1672, ( .82f - life * .65f) * 941) * scale;
                float alpha = Mathf.Sin(life * Mathf.PI) * (.35f + seed * .45f);
                painter.fillColor = new Color(1, .55f + seed * .3f, .19f, alpha);
                painter.BeginPath();
                painter.Arc(point, (1 + seed * 1.4f) * scale, 0, 360);
                painter.Fill();
            }
        }

        public void Dispose()
        {
            animation.Pause();
            generateVisualContent -= Draw;
            Reveal(brand, 1);
            Reveal(navigation, 1);
            RemoveFromHierarchy();
        }
    }
}
