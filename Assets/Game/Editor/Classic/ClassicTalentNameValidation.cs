using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RocketRaja.Classic;
using RocketRaja.Core;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace RocketRaja.Editor
{
    [InitializeOnLoad]
    public static class ClassicTalentNameValidation
    {
        const string Profile = "RocketRaja.LocalOnlyQA.Profile";
        const string Key = "RocketRaja.TalentNameQA";
        const string Evidence = ".utmp/talent-name-fit/UnityQA";

        static ClassicTalentNameValidation() => EditorApplication.playModeStateChanged += ModeChanged;

        public static void RunBatch()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
                throw new InvalidOperationException("Start in graphical Edit Mode to sample each Game View size.");
            Directory.CreateDirectory(Evidence);
            SessionState.SetString(Key + ".previous", SessionState.GetString(Profile, ""));
            SessionState.SetString(Profile, Path.Combine(Path.GetTempPath(), "RocketRaja-TalentNameQA-" + Guid.NewGuid().ToString("N")));
            SessionState.SetBool(Key, true);
            SessionState.SetInt(Key + ".exit", 1);
            EditorSceneManager.playModeStartScene = null;
            EditorSceneManager.OpenScene("Assets/Scenes/Bootstrap.unity");
            ClassicImportQA.Viewport(360, 540);
            EditorApplication.EnterPlaymode();
        }

        static void ModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode) Validate();
            if (change != PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetBool(Key, false);
            SessionState.SetString(Profile, SessionState.GetString(Key + ".previous", ""));
            EditorApplication.Exit(SessionState.GetInt(Key + ".exit", 1));
        }

        static async void Validate()
        {
            try
            {
                ClassicUI ui = null;
                await Until(() =>
                {
                    ui = UnityEngine.Object.FindAnyObjectByType<ClassicApplication>()?.ui;
                    return ui && ui.application.Ready;
                }, "production Main");
                var fixtureRoot = SessionState.GetString(Profile, "");
                if (ui.driver.IsAccount || string.IsNullOrEmpty(fixtureRoot) || ui.driver.GuestProfileRoot != fixtureRoot)
                    throw new InvalidOperationException("Talent QA requires its own isolated guest profile.");
                if (ui.Engine.GrandFinaleIntroPending || ui.CurrentDialog == ClassicGrandFinale.IntroRoute)
                {
                    await Until(() => ui.CurrentDialog == ClassicGrandFinale.IntroRoute, "Finale intro");
                    ui.Close();
                    await Until(() => ui.CurrentDialog == "", "Finale dismissal");
                }
                if (!ui.driver.Command(engine => engine.SkipTutorial()))
                    throw new InvalidOperationException("Could not skip onboarding in the Talent test fixture.");
                await Until(() => ui.CurrentDialog == "Naming", "post-tutorial naming");
                ui.Close();
                await Until(() => ui.CurrentDialog == "", "return to Home");
                ui.Engine.State.reducedMotion = true;
                ui.Refresh();
                var cards = ui.Engine.Data.Cards;
                if (cards.Count != 28 || cards.GroupBy(card => card.tier).Count() != 3)
                    throw new InvalidOperationException("Expected all 28 card identities and all three rarities.");

                var failures = new List<string>();
                var reveal = ui.textBindings.Single(binding => binding.key == "reveal-name").text;
                var revealFrame = ui.imageBindings.Single(binding => binding.key == "reveal-frame").image;
                var full = ui.textBindings.Single(binding => binding.key == "full-name").text;
                var fullView = ui.dialogs.Single(view => view.route == "CardDetail");
                var legacy = ui.panels.Single(view => view.route == "Legacy").scroll;
                foreach (var size in new[] { (360, 540), (360, 800), (390, 844) })
                {
                    ClassicImportQA.Viewport(size.Item1, size.Item2);
                    await Until(() => Screen.width == size.Item1 && Screen.height == size.Item2, "viewport resize");
                    string viewport = size.Item1 + "x" + size.Item2;
                    ui.SetTab("Legacy");
                    foreach (int level in new[] { 0, 1, 999999999 })
                    {
                        Array.Fill(ui.Engine.State.cardLevels, (Natural)level);
                        ui.Refresh();
                        SettleLayout(ui);
                        for (int i = 0; i < cards.Count; i++)
                        {
                            var cell = ui.cards[i];
                            CheckName(cell.name, cards[i].name, cell.frame.rectTransform, Plaque(cell.frame.rectTransform, cards[i].tier),
                                2, viewport + " collection level " + level, failures);
                        }
                    }

                    foreach (int level in new[] { 1, 999999999 })
                    {
                        Array.Fill(ui.Engine.State.cardLevels, (Natural)level);
                        for (int i = 0; i < cards.Count; i++)
                        {
                            ui.Handle("Card", i.ToString());
                            SettleLayout(ui);
                            if (ui.CurrentDialog != "CardDetail") throw new InvalidOperationException("Full card did not open for " + cards[i].id);
                            var frame = fullView.window;
                            var title = BoundsIn(frame, full.rectTransform);
                            var badge = BoundsIn(frame, (RectTransform)frame.Find("Level badge"));
                            var rarity = BoundsIn(frame, (RectTransform)frame.Find("Rarity"));
                            var close = BoundsIn(frame, (RectTransform)frame.Find("Close"));
                            var titleBand = Rect.MinMaxRect(frame.rect.xMin + frame.rect.width * .11f, title.yMin,
                                frame.rect.xMax - frame.rect.width * .11f, title.yMax);
                            CheckName(full, cards[i].name, frame, titleBand, 1, viewport + " full card level " + level, failures);
                            if (title.yMin < Mathf.Max(badge.yMax, rarity.yMax) - .05f || title.yMax > close.yMin + .05f)
                                failures.Add(viewport + " full card header overlaps a control: " + cards[i].name);
                            if (size == (390, 844) && level == 1 && (cards[i].id == "C14" || cards[i].id == "L02"))
                                await Capture("full-" + cards[i].id);
                            ui.SetTab("Legacy");
                        }
                    }

                    for (int i = 0; i < cards.Count; i++)
                    {
                        foreach (bool duplicate in new[] { false, true })
                        {
                            var before = (Natural)(duplicate ? 1 : 0);
                            var after = before + (Natural)1;
                            ui.Engine.State.cardLevels[i] = after;
                            ui.Engine.State.reveal = new DrawReveal
                            {
                                operationId = Guid.NewGuid().ToString("N"), cardId = cards[i].id,
                                payment = "credit", before = before, after = after, pending = true
                            };
                            ui.Open("DrawReveal");
                            SettleLayout(ui);
                            if (ui.CurrentDialog != "DrawReveal" || !ui.revealFront.activeInHierarchy ||
                                revealFrame.sprite != ui.miniFrames[(int)cards[i].tier])
                                throw new InvalidOperationException("The live draw reveal did not show " + cards[i].id);
                            CheckName(reveal, cards[i].name, revealFrame.rectTransform, Plaque(revealFrame.rectTransform, cards[i].tier),
                                2, viewport + (duplicate ? " duplicate reveal" : " new reveal"), failures);
                            if (size == (390, 844) && duplicate && (cards[i].id == "C10" || cards[i].id == "R10" || cards[i].id == "L02"))
                                await Capture("reveal-" + cards[i].id);
                            ui.SetTab("Legacy");
                            ui.Engine.State.reveal = DrawReveal.Empty();
                        }
                    }
                    if (size == (390, 844))
                    {
                        for (int i = 0; i < cards.Count; i++) ui.Engine.State.cardLevels[i] = i % 3 == 1 ? 0 : 1;
                        ui.Refresh();
                        SettleLayout(ui);
                        ScrollTo(legacy, (RectTransform)ui.cards[5].button.transform);
                        await Capture("collection-common");
                        ScrollTo(legacy, (RectTransform)ui.cards[23].button.transform);
                        await Capture("collection-rare-legendary");
                    }
                    Debug.Log("Measured 196 Talent names at " + viewport + " across collection, full card and reveal.");
                }
                if (failures.Count != 0)
                    throw new InvalidOperationException(failures.Count + " Talent name failures\n" + string.Join("\n", failures));
                Debug.Log("PASS 588 Talent name cases in three mobile viewports across all 28 cards and three rarities.");
                SessionState.SetInt(Key + ".exit", 0);
            }
            catch (Exception error) { Debug.LogException(error); }
            finally { EditorApplication.ExitPlaymode(); }
        }

        static void SettleLayout(ClassicUI ui)
        {
            ui.GetComponent<ClassicLayout>().Apply();
            Canvas.ForceUpdateCanvases();
        }

        static void CheckName(TMP_Text label, string expected, RectTransform frame, Rect allowed, int maxLines,
            string scenario, List<string> failures)
        {
            label.ForceMeshUpdate(true, true);
            var info = label.textInfo;
            var glyphs = info.characterInfo.Take(info.characterCount).Where(character => character.isVisible).ToArray();
            if (label.text != expected || label.isTextTruncated || label.isTextOverflowing ||
                !glyphs.Select(character => character.character).SequenceEqual(expected.Where(character => !char.IsWhiteSpace(character))) ||
                info.lineCount > maxLines)
            {
                failures.Add(scenario + " truncates or wraps past " + maxLines + " lines: " + expected +
                    " (size " + label.fontSize + "/" + label.fontSizeMax + ", lines " + info.lineCount +
                    ", box " + label.rectTransform.rect.size + ", shown " + new string(glyphs.Select(glyph => glyph.character).ToArray()) + ")");
                return;
            }

            Rect Ink(IEnumerable<TMP_CharacterInfo> run)
            {
                var points = run.SelectMany(character => new[] { character.bottomLeft, character.topRight })
                    .Select(point => (Vector2)frame.InverseTransformPoint(label.transform.TransformPoint(point))).ToArray();
                return Rect.MinMaxRect(points.Min(point => point.x), points.Min(point => point.y),
                    points.Max(point => point.x), points.Max(point => point.y));
            }
            var ink = Ink(glyphs);
            if (ink.xMin < allowed.xMin - .15f || ink.xMax > allowed.xMax + .15f ||
                ink.yMin < allowed.yMin - .15f || ink.yMax > allowed.yMax + .15f)
                failures.Add(scenario + " ink outside the plate: " + expected + " " + ink + " / " + allowed);
            if (Mathf.Abs(ink.center.y - allowed.center.y) > .5f ||
                glyphs.GroupBy(character => character.lineNumber).Any(line => Mathf.Abs(Ink(line).center.x - allowed.center.x) > .5f))
                failures.Add(scenario + " ink off center: " + expected + " " + ink.center + " / " + allowed.center);
        }

        static Rect Plaque(RectTransform frame, CardTier tier)
        {
            var rect = frame.rect;
            // Safe cream interior measured from the three textures, including the Rare flowers.
            var bounds = tier switch
            {
                CardTier.Rare => Rect.MinMaxRect(.244f, .092f, .756f, .242f),
                CardTier.Legendary => Rect.MinMaxRect(.17f, .112f, .83f, .244f),
                _ => Rect.MinMaxRect(.17f, .11f, .83f, .25f)
            };
            return Rect.MinMaxRect(rect.xMin + rect.width * bounds.xMin, rect.yMin + rect.height * bounds.yMin,
                rect.xMin + rect.width * bounds.xMax, rect.yMin + rect.height * bounds.yMax);
        }

        static Rect BoundsIn(RectTransform frame, RectTransform item)
        {
            var min = frame.InverseTransformPoint(item.TransformPoint(item.rect.min));
            var max = frame.InverseTransformPoint(item.TransformPoint(item.rect.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        static void ScrollTo(ScrollRect scroll, RectTransform card)
        {
            float overflow = scroll.content.rect.height - scroll.viewport.rect.height;
            if (overflow <= 0) return;
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.content, card);
            scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01((scroll.content.rect.yMax - bounds.center.y -
                scroll.viewport.rect.height * .5f) / overflow);
            scroll.StopMovement();
        }

        static async Task Capture(string name)
        {
            await Task.Delay(180);
            ClassicImportQA.Capture(Path.Combine(Evidence, name + ".png"));
        }

        static async Task Until(Func<bool> ready, string step)
        {
            double deadline = EditorApplication.timeSinceStartup + 15;
            while (!ready())
            {
                if (EditorApplication.timeSinceStartup >= deadline) throw new TimeoutException("Waiting for " + step);
                await Task.Delay(30);
            }
        }
    }
}
