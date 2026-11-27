using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Classic
{
    public sealed partial class ClassicMotion
    {
        [Serializable]
        public struct KeeperFrame
        {
            public Sprite sprite;
            public int milliseconds;
        }

        public KeeperFrame[] keeperIdle = Array.Empty<KeeperFrame>();
        public KeeperFrame[] keeperMilestone = Array.Empty<KeeperFrame>();
        public KeeperFrame[] keeperSpeech = Array.Empty<KeeperFrame>();
        public KeeperFrame[] keeperRestock = Array.Empty<KeeperFrame>();
        public KeeperFrame[] keeperWelcome = Array.Empty<KeeperFrame>();
        public KeeperFrame[] keeperPrestige = Array.Empty<KeeperFrame>();
        public KeeperFrame[] keeperBulkOrder = Array.Empty<KeeperFrame>();
        public KeeperFrame[] keeperFestivalRush = Array.Empty<KeeperFrame>();
        public KeeperFrame[] keeperQuiet = Array.Empty<KeeperFrame>();
        public Image keeperSkillPortrait;

        const float QuietInterval = 18f;
        readonly Queue<KeeperFrame[]> keeperQueue = new Queue<KeeperFrame[]>();
        ClassicUI keeperOwner;
        Image keeperImage;
        KeeperFrame[] keeperGesture, keeperSkillGesture;
        float idleDuration, idleElapsed, gestureElapsed, skillElapsed, quietElapsed, speechElapsed = -1;
        int? visibleDialogue;
        bool showingSpeech;

        void InitializeKeeper()
        {
            keeperImage = keeper.GetComponentInChildren<Image>(true);
            keeperOwner = GetComponent<ClassicUI>();
            foreach (var frame in keeperIdle) idleDuration += frame.milliseconds;
            idleDuration *= .001f;
            ResetKeeper();
        }

        bool CanPlayKeeper(KeeperFrame[] frames) => !reduced && focused && frames.Length != 0;

        public void CelebrateKeeper() => QueueKeeperGesture(keeperMilestone);
        public void RestockKeeper() => QueueKeeperGesture(keeperRestock);

        public void BowKeeper()
        {
            if (!CanPlayKeeper(keeperPrestige)) return;
            keeperQueue.Clear();
            keeperGesture = null;
            QueueKeeperGesture(keeperPrestige);
        }

        public bool PlayKeeperSkill(int skill)
        {
            var frames = skill == 0 ? keeperFestivalRush : skill == 2 ? keeperBulkOrder : null;
            if (frames == null || !CanPlayKeeper(frames)) return false;
            NoteKeeperActivity();
            if (keeperSkillPortrait && keeperOwner && keeperOwner.CurrentDialog == "SkillDetail")
            {
                keeperSkillGesture = frames;
                skillElapsed = 0;
            }
            else QueueKeeperGesture(frames);
            return true;
        }

        internal bool ShowsKeeperSkill(Image artwork) => keeperSkillGesture != null && artwork == keeperSkillPortrait;

        public void NoteKeeperActivity()
        {
            quietElapsed = 0;
            if (keeperGesture == keeperQuiet) keeperGesture = null;
        }

        void QueueKeeperGesture(KeeperFrame[] frames)
        {
            if (!CanPlayKeeper(frames)) return;
            NoteKeeperActivity();
            if (keeperGesture != frames && !keeperQueue.Contains(frames)) keeperQueue.Enqueue(frames);
        }

        public void SetKeeperDialogue(int? serial)
        {
            if (visibleDialogue == serial) return;
            visibleDialogue = serial;
            speechElapsed = serial.HasValue ? 0 : -1;
            if (serial.HasValue) NoteKeeperActivity();
            if (!serial.HasValue && showingSpeech) ShowKeeperIdle();
        }

        void AnimateKeeper(bool ambient)
        {
            // The skill artwork is visible inside its dialog while the stall is paused.
            AnimateKeeperSkill();
            if (!ambient || !keeperImage || idleDuration <= 0) return;

            if (AnimateKeeperGesture()) return;

            if (speechElapsed >= 0)
            {
                var speech = FrameAt(keeperSpeech, speechElapsed);
                if (speech)
                {
                    showingSpeech = true;
                    ShowKeeperFrame(speech);
                    speechElapsed += Mathf.Min(Time.unscaledDeltaTime, .10f);
                    return;
                }
                speechElapsed = -1;
            }

            ShowKeeperIdle();
            idleElapsed = Mathf.Repeat(idleElapsed + Time.unscaledDeltaTime, idleDuration);
            if (visibleDialogue.HasValue || !keeperOwner || keeperOwner.CurrentTab != "Home" || keeperQuiet.Length == 0)
            {
                quietElapsed = 0;
                return;
            }

            quietElapsed += Time.unscaledDeltaTime;
            if (quietElapsed >= QuietInterval)
            {
                quietElapsed = 0;
                StartKeeperGesture(keeperQuiet);
            }
        }

        bool AnimateKeeperGesture()
        {
            if (keeperGesture != null)
            {
                // Preserve the shortest poses when a purchase stalls a frame.
                gestureElapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                var frame = FrameAt(keeperGesture, gestureElapsed);
                if (frame)
                {
                    ShowKeeperFrame(frame);
                    return true;
                }
                keeperGesture = null;
                idleElapsed = 0;
            }

            if (keeperQueue.Count == 0) return false;
            StartKeeperGesture(keeperQueue.Dequeue());
            return true;
        }

        void StartKeeperGesture(KeeperFrame[] frames)
        {
            keeperGesture = frames;
            // The triggering purchase's frame time precedes the first visible pose.
            gestureElapsed = 0;
            showingSpeech = false;
            ShowKeeperFrame(frames[0].sprite);
        }

        void AnimateKeeperSkill()
        {
            if (keeperSkillGesture == null) return;
            if (!keeperSkillPortrait || !keeperSkillPortrait.isActiveAndEnabled ||
                reduced || !focused || !keeperOwner || keeperOwner.CurrentDialog != "SkillDetail")
            {
                ResetKeeperSkill();
                return;
            }

            var frame = FrameAt(keeperSkillGesture, skillElapsed);
            if (!frame)
            {
                ResetKeeperSkill();
                return;
            }

            if (keeperSkillPortrait.overrideSprite != frame) keeperSkillPortrait.overrideSprite = frame;
            skillElapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
        }

        void ResetKeeperSkill()
        {
            keeperSkillGesture = null;
            if (keeperSkillPortrait) keeperSkillPortrait.overrideSprite = null;
        }

        void ResetKeeper()
        {
            idleElapsed = 0;
            quietElapsed = 0;
            keeperQueue.Clear();
            keeperGesture = null;
            ResetKeeperSkill();
            ShowKeeperIdle();
        }

        void ShowKeeperIdle()
        {
            showingSpeech = false;
            if (keeperImage) ShowKeeperFrame(FrameAt(keeperIdle, idleElapsed));
        }

        void ShowKeeperFrame(Sprite sprite)
        {
            if (keeperImage.overrideSprite != sprite) keeperImage.overrideSprite = sprite;
        }

        internal static Sprite FrameAt(KeeperFrame[] frames, float elapsed)
        {
            float remaining = elapsed * 1000;
            foreach (var frame in frames)
            {
                remaining -= frame.milliseconds;
                if (remaining < 0) return frame.sprite;
            }
            return null;
        }
    }
}
