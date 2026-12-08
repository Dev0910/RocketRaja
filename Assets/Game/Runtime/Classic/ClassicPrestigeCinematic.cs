using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    /// <summary>The full-screen Prestige cutscene, using the game's saved district and shopkeeper art.</summary>
    public sealed class ClassicPrestigeCinematic : MonoBehaviour
    {
        public const string SkipAction = "PrestigeSkip";
        internal const float RevealAt = 1.46f;
        internal const float Duration = 3.36f;

        public CanvasGroup layer;
        public Image outgoing, incoming, keeper, shade;
        public ClassicPrestigeVfx fireworks;
        public TMP_Text title;
        public Button skip;

        RectTransform viewport;
        ClassicMotion.KeeperFrame[] bow;
        bool firstPrestige;

        internal void Show(Sprite previous, Sprite next, ClassicMotion.KeeperFrame[] frames, bool first)
        {
            viewport = (RectTransform)transform;
            bow = frames;
            firstPrestige = first;
            outgoing.sprite = previous;
            incoming.sprite = next;
            Sample(0);
            gameObject.SetActive(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(skip.gameObject);
        }

        internal void Hide()
        {
            if (!gameObject.activeSelf) return;
            var input = EventSystem.current;
            if (input && input.currentSelectedGameObject == skip.gameObject) input.SetSelectedGameObject(null);
            gameObject.SetActive(false);
            outgoing.sprite = incoming.sprite = keeper.sprite = null;
        }

        internal void Sample(float age)
        {
            layer.alpha = Ease(age, 0, .30f) * (1 - Ease(age, 2.91f, Duration));

            float change = Ease(age, 1.17f, 1.73f);
            incoming.color = WithAlpha(change);
            outgoing.enabled = change < 1;
            incoming.enabled = change > 0;
            if (outgoing.enabled)
                FrameScenery(outgoing, Mathf.Lerp(1.02f, 1.12f, Ease(age, 0, 1.76f)), Mathf.Lerp(-.28f, -.05f, Ease(age, 0, 1.76f)));
            if (incoming.enabled)
            {
                float camera = Ease(age, 1.17f, 3.2f);
                float pan = firstPrestige ? Mathf.Lerp(.91f, .70f, camera) : Mathf.Lerp(.48f, .20f, camera);
                FrameScenery(incoming, Mathf.Lerp(1.18f, 1.045f, camera), pan);
            }

            float keeperOpacity = Ease(age, .12f, .40f) * (1 - Ease(age, 1.03f, 1.48f));
            keeper.enabled = bow != null && bow.Length > 0 && keeperOpacity > 0;
            if (keeper.enabled)
            {
                keeper.color = WithAlpha(keeperOpacity);
                keeper.sprite = ClassicMotion.FrameAt(bow, Mathf.Max(0, age - .15f)) ?? bow[bow.Length - 1].sprite;
                var bounds = viewport.rect.size;
                var native = keeper.sprite.rect.size;
                float fit = Mathf.Min(bounds.x * .78f / native.x, bounds.y * .65f / native.y);
                keeper.rectTransform.sizeDelta = native * fit;
                keeper.rectTransform.anchoredPosition = Vector2.down * (bounds.y * .035f);
            }

            float caption = Ease(age, 1.91f, 2.21f);
            shade.color = WithAlpha(.90f * caption);
            title.alpha = caption;
            fireworks.Sample(age);
        }

        void FrameScenery(Image art, float zoom, float pan)
        {
            if (!art.sprite) return;
            var size = viewport.rect.size;
            var native = art.sprite.rect.size;
            float cover = Mathf.Max(size.x / native.x, size.y / native.y) * zoom;
            var shot = native * cover;
            art.rectTransform.sizeDelta = shot;
            art.rectTransform.anchoredPosition = new Vector2((shot.x - size.x) * .5f * pan, 0);
        }

        static float Ease(float age, float start, float end) => Mathf.SmoothStep(0, 1, (age - start) / (end - start));
        static Color WithAlpha(float alpha) => new Color(1, 1, 1, alpha);
    }
}
