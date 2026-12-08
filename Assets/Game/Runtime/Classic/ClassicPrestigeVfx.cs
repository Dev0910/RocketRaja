using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    /// <summary>Draws the fireworks and golden sweep on the full-screen Prestige canvas.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ClassicPrestigeVfx : MaskableGraphic
    {
        static readonly Color Honey = new Color32(255, 176, 67, 255);
        static readonly Color Saffron = new Color32(255, 112, 48, 255);
        static readonly Color Rose = new Color32(255, 129, 151, 255);
        static readonly Color Ivory = new Color32(255, 235, 179, 255);
        static readonly float[] WashStops = { -1f, -.55f, -.16f, .14f, .52f, 1f };
        static readonly float[] WashOpacities = { 0f, .28f, .72f, .64f, .22f, 0f };
        static readonly Color[] WashColors = { Saffron, Saffron, Honey, Ivory, Honey, Saffron };

        float age;

        internal void Sample(float seconds)
        {
            age = seconds;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width, rect.height * 1.35f);
            if (scale <= 0) return;

            float light = Range(age, .20f, .60f) * (1 - Range(age, .68f, 1.14f));
            var lamp = new Vector2(.21f, .44f) * scale;
            Glow(mesh, At(rect, .20f, .28f), lamp, Honey, .36f * light);
            Glow(mesh, At(rect, .80f, .28f), lamp, Honey, .36f * light);

            DrawWash(mesh, rect);
            Firework(mesh, rect, scale, .33f, .91f, .26f, .76f, Honey, 3);
            Firework(mesh, rect, scale, .56f, 1.14f, .74f, .68f, Rose, 19);
            Firework(mesh, rect, scale, 1.42f, 1.90f, .53f, .81f, Honey, 31);
            DrawEmbers(mesh, rect, scale);
        }

        void DrawWash(VertexHelper mesh, Rect rect)
        {
            const float start = .96f, end = 1.97f;
            float strength = Range(age, start, ClassicPrestigeCinematic.RevealAt) *
                (1 - Range(age, ClassicPrestigeCinematic.RevealAt, end));
            if (strength <= 0) return;

            float sweep = Range(age, start, end);
            float y = Mathf.Lerp(rect.yMin - .12f * rect.height, rect.yMax, sweep);
            float spread = rect.height * Mathf.Lerp(.23f, .48f, strength);
            float diagonal = .13f * rect.height;
            int first = mesh.currentVertCount;
            for (int i = 0; i < WashStops.Length; i++)
            {
                float edge = y + WashStops[i] * spread;
                var tint = Alpha(WashColors[i], strength * WashOpacities[i]);
                AddVertex(mesh, new Vector2(rect.xMin, Mathf.Clamp(edge - diagonal, rect.yMin, rect.yMax)), tint);
                AddVertex(mesh, new Vector2(rect.xMax, Mathf.Clamp(edge + diagonal, rect.yMin, rect.yMax)), tint);
                if (i == 0) continue;
                int previous = first + (i - 1) * 2;
                mesh.AddTriangle(previous, previous + 2, previous + 1);
                mesh.AddTriangle(previous + 1, previous + 2, previous + 3);
            }
        }

        void Firework(VertexHelper mesh, Rect rect, float scale, float launch, float burst,
            float x, float y, Color tint, int seed)
        {
            if (age < launch || age >= burst + 1.12f) return;

            var center = At(rect, x, y);
            var size = Vector2.one * scale;
            var start = At(rect, x < .5f ? .09f : .91f, .16f);
            var bend = At(rect, x < .5f ? .11f : .89f, .55f);
            float flight = Mathf.Clamp01((age - launch) / (burst - launch));
            if (flight < 1)
            {
                var tip = Rocket(start, bend, center, flight);
                for (int i = 0; i < 8; i++)
                {
                    float head = flight - i * .035f;
                    if (head <= 0) break;
                    var from = Rocket(start, bend, center, Mathf.Max(0, head - .035f));
                    var to = Rocket(start, bend, center, head);
                    float taper = 1 - i / 8f;
                    Streak(mesh, from, to, scale * .012f * taper, Alpha(Saffron, .8f * taper));
                    Streak(mesh, from, to, scale * .005f * taper, Alpha(Ivory, .95f * taper));
                }
                Glow(mesh, tip, size * .071f, tint, .62f);
                Glow(mesh, tip, size * .015f, Ivory, .93f);
                return;
            }

            float elapsed = (age - burst) / 1.12f;
            float expansion = 1 - Mathf.Pow(1 - elapsed, 2.8f);
            float fade = 1 - Range(elapsed, .25f, 1);
            float impact = Range(elapsed, 0, .08f) * (1 - Range(elapsed, .08f, .33f));
            Glow(mesh, center, size * (.09f + expansion * .17f), tint, .54f * impact);

            for (int i = 0; i < 27; i++)
            {
                float variation = Noise(i + seed);
                float angle = (i * 2.399963f) + seed * .41f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float distance = scale * Mathf.Lerp(.12f, .245f, variation);
                var offset = direction * (distance * expansion) + Vector2.down * (.09f * scale * elapsed * elapsed);
                var tip = center + offset;
                var tail = tip - direction * (scale * .067f * fade);
                float spark = fade * Range(elapsed, 0, .09f);
                var edge = i % 4 == 0 ? Honey : tint;
                Streak(mesh, tail, tip, scale * .0055f, Alpha(edge, spark));
                Glow(mesh, tip, size * (.0075f + variation * .007f), i % 3 == 0 ? Ivory : edge, spark * .93f);
            }
        }

        void DrawEmbers(VertexHelper mesh, Rect rect, float scale)
        {
            for (int i = 0; i < 38; i++)
            {
                float birth = .80f + Noise(i + 48) * 1.19f;
                float elapsed = (age - birth) / (ClassicPrestigeCinematic.Duration - birth);
                if (elapsed <= 0 || elapsed >= 1) continue;

                float x = .08f + .84f * Noise(i + 92) + .033f * Mathf.Sin(i + elapsed * 3) * elapsed;
                float y = .26f + .49f * Noise(i + 206) + .20f * elapsed;
                float strength = Range(elapsed, 0, .18f) * (1 - Range(elapsed, .26f, 1));
                float radius = scale * Mathf.Lerp(.004f, .011f, Noise(i + 144));
                var tint = i % 5 == 0 ? Rose : i % 3 == 0 ? Ivory : Honey;
                Glow(mesh, At(rect, x, y), Vector2.one * radius, tint, .9f * strength, 6);
            }
        }

        static Vector2 At(Rect rect, float x, float y) =>
            rect.min + Vector2.Scale(rect.size, new Vector2(x, y));

        static Vector2 Rocket(Vector2 start, Vector2 bend, Vector2 end, float t)
        {
            float p = t * (.47f + .53f * t);
            return Vector2.Lerp(Vector2.Lerp(start, bend, p), Vector2.Lerp(bend, end, p), p);
        }

        static float Range(float t, float start, float end) => Mathf.SmoothStep(0, 1, (t - start) / (end - start));

        static float Noise(int value)
        {
            uint hash = unchecked((uint)value * 2654435761u);
            return ((hash ^ (hash >> 15)) & 1023u) / 1023f;
        }

        static Color Alpha(Color tint, float alpha)
        {
            tint.a = alpha;
            return tint;
        }

        static void AddVertex(VertexHelper mesh, Vector2 point, Color tint) => mesh.AddVert(point, tint, Vector2.zero);

        static void Glow(VertexHelper mesh, Vector2 center, Vector2 radius, Color tint, float alpha, int sides = 12)
        {
            if (alpha <= .002f) return;

            int first = mesh.currentVertCount;
            AddVertex(mesh, center, Alpha(tint, alpha));
            for (int i = 0; i < sides; i++)
            {
                float angle = i * (2 * Mathf.PI / sides);
                var edge = Vector2.Scale(radius, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
                AddVertex(mesh, center + edge * .44f, Alpha(tint, alpha * .42f));
                AddVertex(mesh, center + edge, Alpha(tint, 0));
            }
            for (int i = 0; i < sides; i++)
            {
                int current = first + 1 + 2 * i;
                int next = first + 1 + 2 * ((i + 1) % sides);
                mesh.AddTriangle(first, next, current);
                mesh.AddTriangle(current, next, current + 1);
                mesh.AddTriangle(current + 1, next, next + 1);
            }
        }

        static void Streak(VertexHelper mesh, Vector2 tail, Vector2 head, float width, Color tint)
        {
            var direction = (head - tail).normalized;
            var side = new Vector2(-direction.y, direction.x) * width;
            int first = mesh.currentVertCount;
            AddVertex(mesh, tail, Alpha(tint, 0));
            AddVertex(mesh, head + side, Alpha(tint, 0));
            AddVertex(mesh, head, tint);
            AddVertex(mesh, head - side, Alpha(tint, 0));
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
