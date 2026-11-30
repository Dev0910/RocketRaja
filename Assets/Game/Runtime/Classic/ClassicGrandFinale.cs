using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    [DefaultExecutionOrder(110)]
    public sealed class ClassicGrandFinale : MonoBehaviour
    {
        public const string IntroRoute = "GrandFinaleIntro";
        public const string LightAction = "Light the Grand Diwali Finale";

        public ClassicUI ui;

        public RectTransform introWindow, keeper, lantern, captionBlock;
        public Image keeperArt;
        public CanvasGroup[] shotGroups;
        public RectTransform[] shotArt;
        public TMP_Text speaker, caption, playback;
        public GameObject movieTitle, enterStall;
        public AudioSource dialogue;
        public AudioClip[] voice;
        public Image[] embers, introSparks;

        public static readonly string[] SpokenLines = {
            "See that empty sky? This Diwali, it’s your turn to light it.",
            "Start with one shelf. Sell fireworks, upgrade your stall, and earn your way into bigger markets.",
            "Reach the final sales goal to light the Grand Diwali Finale and become Rocket Raja."
        };

        static readonly float[] BeatMinimum = { 2.9f, 4f, 4.5f };
        static readonly Color[] SparkColors = { new Color32(255, 207, 111, 255), new Color32(255, 170, 82, 255), new Color32(248, 197, 178, 255) };
        readonly float[] beatStarts = new float[3];
        float duration, elapsed;
        int shot = -1;
        bool running, paused, background;

        internal void BeginIntro()
        {
            running = true;
            paused = false;
            elapsed = duration = 0;
            shot = -1;
            for (int i = 0; i < BeatMinimum.Length; i++)
            {
                beatStarts[i] = duration;
                duration += Mathf.Max(BeatMinimum[i], voice[i] ? voice[i].length + .17f : 0);
            }
            DrawIntro();
        }

        internal void TogglePlayback()
        {
            if (ui.CurrentDialog != IntroRoute) return;
            if (!running || elapsed >= duration) { BeginIntro(); return; }
            paused = !paused;
            if (paused) dialogue.Pause();
            else if (!background) dialogue.UnPause();
            playback.text = paused ? "Play" : "Pause";
        }

        internal bool CloseIntro()
        {
            if (ui.Engine.GrandFinaleIntroPending && !ui.driver.Command(e => e.AcknowledgeGrandFinaleIntro()))
                return false;
            StopIntro();
            return true;
        }

        internal void StopIntro()
        {
            running = false;
            if (dialogue) dialogue.Stop();
        }

        void LateUpdate()
        {
            if (ui.CurrentDialog == IntroRoute && running && !paused && !background)
            {
                elapsed = Mathf.Min(duration, elapsed + Time.unscaledDeltaTime);
                DrawIntro();
                if (elapsed >= duration) running = false;
            }
        }

        void DrawIntro()
        {
            int current = elapsed >= beatStarts[2] ? 2 : elapsed >= beatStarts[1] ? 1 : 0;
            if (shot != current)
            {
                shot = current;
                speaker.text = shot == 2 ? "Your goal" : "Shopkeeper";
                caption.text = shot == 2 ? SpokenLines[shot] : "“" + SpokenLines[shot] + "”";
                movieTitle.SetActive(shot == 2);
                captionBlock.anchoredPosition = new Vector2(0, shot == 2 ? 165 : 36);
                dialogue.Stop();
                dialogue.clip = voice[shot];
                if (ui.Engine.State.sound && dialogue.clip && !background) dialogue.Play();
            }
            enterStall.SetActive(elapsed >= duration);
            playback.text = elapsed >= duration ? "Replay" : paused ? "Play" : "Pause";
            bool still = ui.motion.reduced;
            float local = elapsed - beatStarts[shot];
            float dissolve = still || shot == 0 ? 1 : Mathf.SmoothStep(0, 1, local / .7f);
            for (int i = 0; i < shotGroups.Length; i++)
                shotGroups[i].alpha = i == shot ? dissolve : i == shot - 1 && dissolve < 1 ? 1 : 0;
            float phase = still ? 1 : 1 - Mathf.Pow(1 - Mathf.Clamp01(local / 5.5f), 2);
            float zoom = shot == 0 ? Mathf.Lerp(1.03f, 1.20f, phase) :
                shot == 1 ? Mathf.Lerp(1.22f, 1.1f, phase) : Mathf.Lerp(1.24f, 1.02f, phase);
            shotArt[shot].localScale = Vector3.one * (still ? 1 : zoom);
            if (shot == 1)
            {
                float arrive = still ? 1 : Mathf.SmoothStep(0, 1, local / .9f);
                keeperArt.color = new Color(1, 1, 1, arrive);
                keeper.anchoredPosition = new Vector2(34, -8) * (1 - arrive);
                keeper.localRotation = Quaternion.Euler(0, 0, still ? 0 : Mathf.Sin(local * 1.9f) * .8f);
                lantern.localRotation = Quaternion.Euler(0, 0, still ? 0 : Mathf.Sin(local * 2.1f) * 7);
            }
            DrawEmbers(still);
            DrawBursts(introSparks, introWindow.rect.size, still || shot != 2 ? -4 : local);
        }

        void DrawEmbers(bool still)
        {
            Vector2 size = introWindow.rect.size;
            for (int i = 0; i < embers.Length; i++)
            {
                var image = embers[i];
                image.enabled = !still;
                if (still) continue;
                float phase = Mathf.Repeat(elapsed * (.067f + (i % 5) * .009f) + i * .093f, 1);
                float x = Mathf.Repeat(i * .317f, 1) + .023f * Mathf.Sin(elapsed + i);
                image.rectTransform.anchoredPosition = new Vector2(x * size.x, (.08f + .75f * phase) * size.y);
                image.color = new Color(1, .79f, .46f, .53f * Mathf.Sin(Mathf.PI * phase));
            }
        }

        static void DrawBursts(Image[] sprites, Vector2 size, float time)
        {
            int index = 0;
            for (int b = 0; b < 5 && index < sprites.Length; b++)
            {
                float age = time - (.28f + b * .53f);
                if (age < 0 || age > 1.45f) continue;
                var center = new Vector2((.40f + b % 3 * .15f) * size.x, (.79f - b % 3 * .058f) * size.y - 25 * age * age);
                float radius = (1 - Mathf.Exp(-age * 2.65f)) * Mathf.Min(size.x, size.y) * (.105f + b % 2 * .02f);
                for (int ray = 0; ray < 22 && index < sprites.Length; ray++)
                {
                    var sprite = sprites[index++];
                    float angle = ray * 360f / 22 + b * 13f;
                    float radians = angle * Mathf.Deg2Rad;
                    var direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                    sprite.rectTransform.anchoredPosition = center + direction * radius * (.52f + ray % 8 * .074f);
                    sprite.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
                    sprite.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(5.5f, 1f, age / 1.45f), ray % 4 == 0 ? 1.8f : 1.2f);
                    Color color = SparkColors[(b + (ray % 4 == 0 ? 1 : 0)) % SparkColors.Length];
                    color.a = .93f * Mathf.Pow(1 - age / 1.45f, 1.18f);
                    sprite.color = color;
                    sprite.enabled = true;
                }
            }
            for (; index < sprites.Length; index++) sprites[index].enabled = false;
        }

        void OnApplicationPause(bool value)
        {
            background = value;
            if (!running) return;
            if (value) dialogue.Pause();
            else if (!paused && ui.Engine.State.sound) dialogue.UnPause();
        }

        void OnDisable() => StopIntro();
    }
}
