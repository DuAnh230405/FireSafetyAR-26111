using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FireSafety
{
    public struct ActionLine
    {
        public bool Good;
        public string Text;

        public ActionLine(bool good, string text)
        {
            Good = good;
            Text = text;
        }
    }

    /// <summary>A context button on the action HUD: a tap button, or a hold button whose progress fills from the left.</summary>
    public struct HudAction
    {
        public string Id;
        public string Text;
        public Color Color;
        public bool Hold;
        public Action OnTap;

        public static HudAction Tap(string id, string text, Color color, Action onTap)
        {
            return new HudAction { Id = id, Text = text, Color = color, Hold = false, OnTap = onTap };
        }

        public static HudAction HoldButton(string id, string text, Color color)
        {
            return new HudAction { Id = id, Text = text, Color = color, Hold = true, OnTap = null };
        }
    }

    public sealed class DrillResult
    {
        public bool Passed;
        public string Reason;
        public float Score;
        public int Stars;
        public float Seconds;
        public int HazardContacts;
        public int WrongActions;
        public float MinAir;
        public float BreathedSmokeSeconds;
        public bool ReachedDoorB;
        public bool ReachedAssembly;
        public bool TouchedFire;
        public bool BagDwelled;
        public bool PickedBag;
        public bool UsedExtinguisher;
        public bool WentDoorA;
        public bool ReturnedInside;
        public float FpsAverage;
        public float FpsMin;

        // Extinguisher scenario only.
        public string Mode = string.Empty;
        public string Situation = string.Empty;
        public string LeaveCause = string.Empty;
        public float PowderUsed;
        public float BaseShare;
        public float SweepShare;
        public int GaugeMisreads;
        public float ReactionSeconds = -1f;
        public readonly List<ActionLine> Actions = new List<ActionLine>();
    }

    /// <summary>
    /// Runtime uGUI (Screen Space Overlay, 1080x1920 reference, safe area). Full-screen panels never block raycasts,
    /// so world taps reach the AR floor; only buttons are interactive.
    /// </summary>
    public sealed class DrillScreens
    {
        static readonly Color Dark = new Color(0.07f, 0.08f, 0.1f, 0.92f);
        static readonly Color Card = new Color(0.1f, 0.11f, 0.14f, 0.85f);
        static readonly Color Red = new Color(0.82f, 0.16f, 0.12f, 1f);
        static readonly Color Green = new Color(0.12f, 0.62f, 0.32f, 1f);
        static readonly Color Blue = new Color(0.16f, 0.45f, 0.85f, 1f);
        static readonly Color Grey = new Color(0.32f, 0.34f, 0.38f, 1f);
        static readonly Color Amber = new Color(1f, 0.78f, 0.25f, 1f);

        readonly Font font;
        readonly RectTransform safeRoot;
        struct TapButton
        {
            public RectTransform Rect;
            public Action Action;
        }

        readonly List<TapButton> buttons = new List<TapButton>();
        readonly RawImage vignette;
        readonly Image flash;
        readonly RawImage heat;
        GameObject screen;
        Rect appliedSafeArea;
        float flashAlpha;

        // HUD references (valid while the HUD is shown).
        Text hudTimer;
        Text hudHint;
        Text hudFps;
        Text hudPerf;
        RectTransform airFill;
        Image airFillImage;

        // Action HUD (blocked-exit scenario): context buttons, hold progress and the phone keypad.
        sealed class HoldButtonRef
        {
            public string Id;
            public RectTransform Rect;
            public RectTransform Fill;
        }

        RectTransform actionPanel;
        string actionKey;
        readonly List<GameObject> actionObjects = new List<GameObject>();
        readonly List<HoldButtonRef> holdButtons = new List<HoldButtonRef>();
        GameObject keypad;
        Text keypadDisplay;
        RectTransform guideArrow;
        RawImage guideArrowImage;
        Text guideLabel;
        GameObject guideRow;
        static Texture2D arrowTexture;
        string keypadBuffer = string.Empty;

        public static readonly Color ActionBlue = Blue;
        public static readonly Color ActionRed = Red;
        public static readonly Color ActionGreen = Green;
        public static readonly Color ActionGrey = Grey;

        // Instruction references (scan / calibration).
        Text instructionBody;
        Text instructionError;
        Text bigLabel;

        public DrillScreens(Transform parent, Font font)
        {
            this.font = font;

            var canvasGo = new GameObject("DrillUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            // Match the width like the drill HUD: same size on every phone, taller phones get more free space instead of bigger buttons.
            scaler.matchWidthOrHeight = 0f;

            var root = (RectTransform)canvasGo.transform;

            vignette = NewRawImage(root, "Vignette");
            vignette.texture = TextureFactory.Vignette(256);
            vignette.color = new Color(1f, 1f, 1f, 0f);

            heat = NewRawImage(root, "Heat");
            heat.texture = TextureFactory.Vignette(256, new Color32(235, 60, 20, 255));
            heat.color = new Color(1f, 1f, 1f, 0f);

            flash = NewImage(root, "RedFlash", new Color(0.9f, 0.05f, 0.05f, 0f));

            safeRoot = NewRect(root, "SafeArea");
            Stretch(safeRoot);
            ApplySafeArea();
        }

        // ---------- per-frame ----------

        public void Tick(float dt)
        {
            if (Screen.safeArea != appliedSafeArea) ApplySafeArea();
            if (flashAlpha > 0f)
            {
                flashAlpha = Mathf.Max(0f, flashAlpha - dt * 1.5f);
                flash.color = new Color(0.9f, 0.05f, 0.05f, flashAlpha);
            }
        }

        public void Flash()
        {
            flashAlpha = 0.45f;
        }

        public void SetVignette(float strength01)
        {
            vignette.color = new Color(1f, 1f, 1f, Mathf.Clamp01(strength01));
        }

        /// <summary>Red glow around the edges: the learner stands too close to the fire.</summary>
        public void SetHeat(float strength01)
        {
            heat.color = new Color(1f, 1f, 1f, Mathf.Clamp01(strength01));
        }

        /// <summary>
        /// Handles a screen tap on our buttons directly (no EventSystem needed: the XRI AR rig replaces the UI input module).
        /// Returns true when the tap hit a visible button, so it is not used as a world tap.
        /// </summary>
        public bool HandleTap(Vector2 screenPoint)
        {
            Action hit = null;
            bool onButton = false;
            for (int i = buttons.Count - 1; i >= 0; i--)
            {
                RectTransform rt = buttons[i].Rect;
                if (rt == null)
                {
                    buttons.RemoveAt(i);
                    continue;
                }
                if (rt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPoint, null))
                {
                    onButton = true;
                    hit = buttons[i].Action;
                    break;
                }
            }
            if (hit != null) hit();
            return onButton;
        }

        // ---------- screens ----------

        public void ShowHome(Action onStart)
        {
            var col = NewScreen(Dark, 56f, 24f);
            Spacer(col, 1f);
            var hero = NewCard(col, 420f);
            hero.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.PanelStrong, 0.96f);
            Label(hero, VN.AppTitle, 70, HudPalette.Text, 210f, FontStyle.Bold);
            Label(hero, VN.AppSubtitle, 38, Amber, 64f, FontStyle.Bold);
            Label(hero, VN.AreaNote, 32, HudPalette.TextDim, 96f, FontStyle.Normal);
            Spacer(col, 0.45f);
            Button(col, VN.StartButton, HudPalette.Danger, 156f, onStart);
            Spacer(col, 0.85f);
            var noteCard = NewCard(col, 165f);
            noteCard.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.Panel, 0.78f);
            Label(noteCard, VN.SafetyNote, 26, HudPalette.TextDim, 120f, FontStyle.Italic);
        }

        public void ShowScenarioMenu(ScenarioDefinition[] scenarios, Action<ScenarioDefinition> onPick, Action onBack)
        {
            var col = NewScreen(Dark, 44f, 18f);
            Label(col, VN.ScenarioMenuTitle, 54, HudPalette.Text, 92f, FontStyle.Bold);
            bool main = true;
            RectTransform unfinished = null;
            foreach (var s in scenarios)
            {
                if (s == null) continue;
                var picked = s;
                if (s.enabled && s.inProgress)
                {
                    // Unfinished scenarios share one quiet card: a heading, one note and their names.
                    if (unfinished == null)
                    {
                        Spacer(col, 0.15f);
                        int count = Array.FindAll(scenarios, x => x != null && x.enabled && x.inProgress).Length;
                        unfinished = NewCard(col, 142f + 100f * count);
                        unfinished.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.Panel, 0.75f);
                        Label(unfinished, VN.InProgress, 32, Amber, 44f, FontStyle.Bold);
                        FitText(Label(unfinished, VN.InProgressNote, 27, HudPalette.TextDim, 40f, FontStyle.Normal), 22, 27);
                    }
                    Button(unfinished, s.title, HudPalette.Neutral, 92f, () => onPick(picked));
                    continue;
                }
                if (main && s.enabled)
                {
                    main = false;
                    Label(col, VN.MainScenario, 32, HudPalette.Safe, 46f, FontStyle.Bold);
                }
                var card = NewCard(col, s.enabled ? 248f : 206f);
                card.GetComponent<Image>().color = s.enabled
                    ? HudPalette.WithAlpha(HudPalette.PanelStrong, 0.92f)
                    : HudPalette.WithAlpha(HudPalette.Panel, 0.65f);
                if (s.enabled)
                {
                    Button(card, s.title, HudPalette.Safe, 108f, () => onPick(picked));
                    Label(card, s.description, 27, HudPalette.TextDim, 96f, FontStyle.Normal);
                }
                else
                {
                    Button(card, s.title + " · " + VN.ComingSoon, HudPalette.Neutral, 92f, null);
                    Label(card, s.description, 26, new Color(0.62f, 0.64f, 0.68f), 72f, FontStyle.Italic);
                }
            }
            Spacer(col, 1f);
            Button(col, VN.BackButton, HudPalette.Neutral, 104f, onBack);
        }

        /// <summary>
        /// The situation in words, then the choice between a test run and practice. Practice offers one button per situation.
        /// </summary>
        public void ShowBriefing(string title, string body, string testText, string testNote, Action onTest,
            string practiceText, (string text, Action action)[] practice, string backText, Action onBack)
        {
            var col = NewScreen(new Color(0.07f, 0.08f, 0.1f, 0.72f), 48f, 22f);
            Spacer(col, 1f);
            var card = NewCard(col, 520f);
            card.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.PanelStrong, 0.88f);
            AddTextShadow(Label(card, title, 54, Amber, 90f, FontStyle.Bold));
            FitText(Label(card, body, 38, HudPalette.Text, 370f, FontStyle.Normal), 28, 38);
            Spacer(col, 1f);
            Label(col, practiceText, 32, Amber, 60f, FontStyle.Bold);
            for (int i = 0; i < practice.Length; i += 2)
            {
                var row = ButtonRow(col, 104f);
                Button(row, practice[i].text, Blue, 104f, practice[i].action);
                if (i + 1 < practice.Length) Button(row, practice[i + 1].text, Blue, 104f, practice[i + 1].action);
            }
            Label(col, testNote, 32, Amber, 60f, FontStyle.Bold);
            Button(col, testText, Green, 140f, onTest);
            Button(col, backText, Grey, 92f, onBack);
        }

        /// <summary>Top card with a title, body and an error line, over the live camera.</summary>
        public void ShowInstruction(string title, string body, Action onQuit)
        {
            var col = NewScreen(new Color(0f, 0f, 0f, 0f), 32f, 14f);
            var card = NewCard(col, 400f);
            card.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.PanelStrong, 0.88f);
            var head = Label(card, title, 42, Amber, 64f, FontStyle.Bold);
            AddTextShadow(head);
            instructionBody = Label(card, body, 32, HudPalette.Text, 184f, FontStyle.Normal);
            FitText(instructionBody, 24, 32);
            instructionError = Label(card, string.Empty, 30, new Color(1f, 0.55f, 0.35f), 76f, FontStyle.Bold);
            FitText(instructionError, 22, 30);
            Spacer(col, 1f);
            if (onQuit != null)
            {
                var bottom = ButtonRow(col, 96f);
                Spacer(bottom, 1.4f);
                var q = Button(bottom, VN.QuitButton, HudPalette.WithAlpha(HudPalette.Neutral, 0.92f), 96f, onQuit);
                q.GetComponent<LayoutElement>().flexibleWidth = 1f;
            }
        }

        public void SetInstruction(string body, string error)
        {
            if (instructionBody != null && body != null) instructionBody.text = body;
            if (instructionError != null) instructionError.text = error ?? string.Empty;
        }

        public void ShowBigMessage(string text)
        {
            var col = NewScreen(new Color(0f, 0f, 0f, 0.42f), 56f, 0f);
            Spacer(col, 1f);
            var badge = NewCard(col, 440f);
            badge.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.PanelStrong, 0.85f);
            bigLabel = Label(badge, text, 116, HudPalette.Text, 380f, FontStyle.Bold);
            AddTextShadow(bigLabel);
            Spacer(col, 1f);
        }

        public void SetBigMessage(string text)
        {
            if (bigLabel != null) bigLabel.text = text;
        }

        public void ShowHud(Action onQuit)
        {
            BuildHud(onQuit, false);
        }

        /// <summary>The HUD plus a panel of context buttons above the bottom row (blocked-exit scenario).</summary>
        public void ShowActionHud(Action onQuit)
        {
            BuildHud(onQuit, true);
        }

        void BuildHud(Action onQuit, bool withActions)
        {
            var col = NewScreen(new Color(0f, 0f, 0f, 0f), 30f, 12f);

            var top = NewCard(col, 246f);
            top.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.PanelStrong, 0.86f);
            var row = NewRect(top, "TopRow");
            var rowLayout = row.gameObject.AddComponent<LayoutElement>();
            rowLayout.preferredHeight = 104f;
            hudTimer = AbsoluteText(row, "00:00", 62, HudPalette.Text, new Vector2(0f, 0f), new Vector2(0.62f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            AddTextShadow(hudTimer);
            AbsoluteButton(row, VN.QuitButton, HudPalette.Neutral, new Vector2(0.66f, 0.06f), new Vector2(1f, 0.94f), onQuit);
            hudHint = Label(top, VN.HintStart, 36, Amber, 104f, FontStyle.Bold);
            FitText(hudHint, 26, 36);
            AddTextShadow(hudHint);

            // Air bar (rounded + clipped like DrillHudKit meters).
            var airRow = NewRect(col, "AirBar");
            airRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            var bg = NewImage(airRow, "Bg", HudPalette.Panel);
            bg.sprite = HudSprites.Rounded;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 2f;
            Stretch(bg.rectTransform);
            var airClip = NewRect(airRow, "Clip");
            Stretch(airClip);
            airClip.gameObject.AddComponent<RectMask2D>();
            airFillImage = NewImage(airClip, "Fill", new Color(0.22f, 0.72f, 0.95f, 1f));
            airFillImage.sprite = HudSprites.Rounded;
            airFillImage.type = Image.Type.Sliced;
            airFillImage.pixelsPerUnitMultiplier = 2f;
            airFill = airFillImage.rectTransform;
            airFill.anchorMin = new Vector2(0f, 0f);
            airFill.anchorMax = new Vector2(1f, 1f);
            airFill.offsetMin = Vector2.zero;
            airFill.offsetMax = Vector2.zero;
            var airText = AbsoluteText(airRow, VN.AirLabel, 32, HudPalette.Text, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);
            AddTextShadow(airText);

            if (withActions)
            {
                // On-screen guide: an arrow that turns toward the next place, with its name and distance.
                var guide = NewRect(col, "Guide");
                guide.gameObject.AddComponent<LayoutElement>().preferredHeight = 230f;
                guideRow = guide.gameObject;
                var arrowRt = NewRect(guide, "Arrow");
                arrowRt.anchorMin = new Vector2(0.5f, 1f);
                arrowRt.anchorMax = new Vector2(0.5f, 1f);
                arrowRt.pivot = new Vector2(0.5f, 0.5f);
                arrowRt.sizeDelta = new Vector2(150f, 150f);
                arrowRt.anchoredPosition = new Vector2(0f, -80f);
                guideArrowImage = arrowRt.gameObject.AddComponent<RawImage>();
                guideArrowImage.texture = ArrowTexture();
                guideArrowImage.raycastTarget = false;
                guideArrow = arrowRt;
                guideLabel = AbsoluteText(guide, string.Empty, 38, Color.white, new Vector2(0f, 0f), new Vector2(1f, 0.3f), TextAnchor.MiddleCenter, FontStyle.Bold);
                var shadow = guideLabel.gameObject.AddComponent<Outline>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
                shadow.effectDistance = new Vector2(2f, -2f);
                guideRow.SetActive(false);
            }
            Spacer(col, 1f);
            if (withActions)
            {
                actionPanel = NewRect(col, "Actions");
                actionPanel.gameObject.AddComponent<LayoutElement>().preferredHeight = 620f;
                var layout = actionPanel.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 14f;
                layout.childAlignment = TextAnchor.LowerCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;
            }
            var bottom = NewRect(col, "Bottom");
            bottom.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
            hudFps = AbsoluteText(bottom, "FPS --", 28, new Color(0.6f, 1f, 0.6f, 0.8f), Vector2.zero, new Vector2(0.5f, 1f), TextAnchor.MiddleLeft, FontStyle.Normal);
            hudPerf = AbsoluteText(bottom, string.Empty, 28, Amber, new Vector2(0.5f, 0f), Vector2.one, TextAnchor.MiddleRight, FontStyle.Normal);
        }

        public void UpdateHud(string timer, string hint, bool hintIsWarning, float air01, string fps, bool perfMode)
        {
            if (hudTimer == null) return;
            if (hudTimer.text != timer) hudTimer.text = timer;
            if (hudHint.text != hint) hudHint.text = hint;
            hudHint.color = hintIsWarning ? new Color(1f, 0.45f, 0.35f) : Amber;
            airFill.anchorMax = new Vector2(Mathf.Clamp01(air01), 1f);
            airFillImage.color = air01 > 0.35f ? new Color(0.25f, 0.72f, 0.95f, 1f) : new Color(0.95f, 0.3f, 0.25f, 1f);
            if (hudFps.text != fps) hudFps.text = fps;
            string perf = perfMode ? VN.PerformanceMode : string.Empty;
            if (hudPerf.text != perf) hudPerf.text = perf;
        }

        /// <summary>Rebuilds the context buttons when <paramref name="key"/> changes (so buttons are not rebuilt every frame).</summary>
        public void SetActions(List<HudAction> actions, string key)
        {
            if (actionPanel == null || key == actionKey) return;
            actionKey = key;
            foreach (var go in actionObjects)
            {
                if (go == null) continue;
                go.SetActive(false);
                UnityEngine.Object.Destroy(go);
            }
            actionObjects.Clear();
            holdButtons.Clear();

            foreach (var a in actions)
            {
                var action = a;
                RectTransform rt = Button(actionPanel, a.Text, a.Color, 130f, a.Hold ? null : a.OnTap);
                rt.GetComponent<Image>().color = a.Color;
                var txt = rt.GetComponentInChildren<Text>();
                txt.fontSize = 40;
                actionObjects.Add(rt.gameObject);
                if (!action.Hold) continue;

                var clip = NewRect(rt, "Clip");
                Stretch(clip);
                clip.SetAsFirstSibling();
                clip.gameObject.AddComponent<RectMask2D>();
                var fill = NewImage(clip, "HoldFill", new Color(1f, 1f, 1f, 0.3f)).rectTransform;
                fill.anchorMax = new Vector2(0f, 1f);
                holdButtons.Add(new HoldButtonRef { Id = action.Id, Rect = rt, Fill = fill });
            }
        }

        /// <summary>Id of the hold button under the finger, or null. Ignored while the keypad is open.</summary>
        /// <summary>True when the point is on any button (or the keypad is open), so a touch there is not a touch in the AR scene.</summary>
        public bool IsOverButton(Vector2 screenPoint)
        {
            if (keypad != null) return true;
            foreach (var b in buttons)
            {
                if (b.Rect != null && b.Rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(b.Rect, screenPoint, null)) return true;
            }
            return HeldActionId(screenPoint) != null;
        }

        public string HeldActionId(Vector2 screenPoint)
        {
            if (keypad != null) return null;
            foreach (var h in holdButtons)
            {
                if (h.Rect == null || !h.Rect.gameObject.activeInHierarchy) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(h.Rect, screenPoint, null)) return h.Id;
            }
            return null;
        }

        public void SetHoldProgress(string heldId, float progress01)
        {
            foreach (var h in holdButtons)
            {
                if (h.Fill == null) continue;
                float p = h.Id == heldId ? Mathf.Clamp01(progress01) : 0f;
                h.Fill.anchorMax = new Vector2(p, 1f);
            }
        }

        /// <summary>Shows the guide arrow turned by <paramref name="angleDegrees"/> (0 = straight ahead, positive = to the right).</summary>
        public void SetGuide(bool visible, float angleDegrees, string label, Color color, bool arrived)
        {
            if (guideRow == null) return;
            if (guideRow.activeSelf != visible) guideRow.SetActive(visible);
            if (!visible) return;
            guideArrow.gameObject.SetActive(!arrived);
            guideArrow.localRotation = Quaternion.Euler(0f, 0f, -angleDegrees);
            guideArrowImage.color = color;
            if (guideLabel.text != label) guideLabel.text = label;
            guideLabel.color = color;
        }

        /// <summary>White arrow pointing up (tinted by the RawImage colour), made once at runtime.</summary>
        static Texture2D ArrowTexture()
        {
            if (arrowTexture != null) return arrowTexture;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n - 0.5f;
                    float v = (y + 0.5f) / n;
                    bool head = v >= 0.45f && v <= 0.95f && Mathf.Abs(u) <= (0.95f - v) * 0.9f;
                    bool shaft = v >= 0.08f && v < 0.47f && Mathf.Abs(u) <= 0.12f;
                    float a = head || shaft ? 1f : 0f;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            arrowTexture = tex;
            return tex;
        }

        public bool KeypadOpen => keypad != null;

        /// <summary>Phone keypad over the HUD: digits, delete, call, close. <paramref name="onDial"/> gets the typed number.</summary>
        public void ShowKeypad(Action<string> onDial)
        {
            if (screen == null || keypad != null) return;
            keypadBuffer = string.Empty;
            var rootRt = NewRect(screen.transform, "Keypad");
            Stretch(rootRt);
            keypad = rootRt.gameObject;
            var bg = NewImage(rootRt, "Dim", new Color(0f, 0f, 0f, 0.6f));
            Stretch(bg.rectTransform);

            var card = NewRect(rootRt, "Card");
            card.anchorMin = new Vector2(0.06f, 0.12f);
            card.anchorMax = new Vector2(0.94f, 0.82f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;
            var cardImg = card.gameObject.AddComponent<Image>();
            cardImg.sprite = HudSprites.Rounded;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = HudPalette.PanelStrong;
            cardImg.raycastTarget = false;
            var col = card.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(30, 30, 30, 30);
            col.spacing = 18f;
            col.childControlWidth = true;
            col.childControlHeight = true;
            col.childForceExpandWidth = true;
            col.childForceExpandHeight = false;

            keypadDisplay = Label(card, VNBlockedExit.KeypadEmpty, 80, Color.white, 140f, FontStyle.Bold);

            var gridRt = NewRect(card, "Grid");
            gridRt.gameObject.AddComponent<LayoutElement>().preferredHeight = 4f * 150f + 3f * 18f;
            var grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(270f, 150f);
            grid.spacing = new Vector2(18f, 18f);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "del", "0", "call" };
            foreach (var k in keys)
            {
                string key = k;
                if (key == "del")
                {
                    Button(gridRt, VNBlockedExit.KeypadDelete, Grey, 150f, () =>
                    {
                        if (keypadBuffer.Length > 0) keypadBuffer = keypadBuffer.Substring(0, keypadBuffer.Length - 1);
                        RefreshKeypad();
                    });
                }
                else if (key == "call")
                {
                    Button(gridRt, VNBlockedExit.KeypadCall, Green, 150f, () =>
                    {
                        string number = keypadBuffer;
                        keypadBuffer = string.Empty;
                        RefreshKeypad();
                        if (number.Length > 0 && onDial != null) onDial(number);
                    });
                }
                else
                {
                    Button(gridRt, key, Blue, 150f, () =>
                    {
                        if (keypadBuffer.Length < 6) keypadBuffer += key;
                        RefreshKeypad();
                    });
                }
            }
            Button(card, VNBlockedExit.KeypadClose, Grey, 120f, HideKeypad);
        }

        public void HideKeypad()
        {
            if (keypad == null) return;
            keypad.SetActive(false);
            UnityEngine.Object.Destroy(keypad);
            keypad = null;
            keypadDisplay = null;
            keypadBuffer = string.Empty;
        }

        void RefreshKeypad()
        {
            if (keypadDisplay != null) keypadDisplay.text = keypadBuffer.Length > 0 ? keypadBuffer : VNBlockedExit.KeypadEmpty;
        }

        /// <summary>Window-marking screen: a two-way switch for the window row (corridor / car park), then Done, Undo and Quit.</summary>
        public void ShowMarkWindows(string title, string body, string note, Action onQuit, bool corridorSelected,
            string corridorText, string outsideText, Action pickCorridor, Action pickOutside,
            string doneText, Action onDone, string undoText, Action onUndo)
        {
            var col = NewScreen(new Color(0f, 0f, 0f, 0f), 32f, 14f);
            var card = NewCard(col, 420f);
            card.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.PanelStrong, 0.88f);
            var head = Label(card, title, 40, Amber, 60f, FontStyle.Bold);
            AddTextShadow(head);
            instructionBody = Label(card, body, 30, HudPalette.Text, 172f, FontStyle.Normal);
            FitText(instructionBody, 23, 30);
            var noteLabel = Label(card, note ?? string.Empty, 28, new Color(0.58f, 0.88f, 1f), 64f, FontStyle.Bold);
            FitText(noteLabel, 22, 28);
            instructionError = Label(card, string.Empty, 29, new Color(1f, 0.55f, 0.35f), 66f, FontStyle.Bold);
            FitText(instructionError, 22, 29);
            Spacer(col, 1f);
            var row = ButtonRow(col, 104f);
            Button(row, corridorText, corridorSelected ? new Color(0.88f, 0.52f, 0.10f, 1f) : HudPalette.WithAlpha(HudPalette.Neutral, 0.6f), 104f, pickCorridor);
            Button(row, outsideText, corridorSelected ? HudPalette.WithAlpha(HudPalette.Neutral, 0.6f) : HudPalette.Info, 104f, pickOutside);
            Button(col, doneText, onDone != null ? HudPalette.Safe : HudPalette.WithAlpha(HudPalette.Neutral, 0.55f), 108f, onDone);
            var bottom = ButtonRow(col, 92f);
            Button(bottom, undoText, HudPalette.Neutral, 92f, onUndo);
            if (onQuit != null) Button(bottom, VN.QuitButton, HudPalette.Neutral, 92f, onQuit);
        }

        public void ShowInstructionWithButtons(string title, string body, string note, Action onQuit, params (string text, Action action)[] extra)
        {
            var col = NewScreen(new Color(0f, 0f, 0f, 0f), 32f, 14f);
            var card = NewCard(col, 430f);
            card.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.PanelStrong, 0.88f);
            var head = Label(card, title, 40, Amber, 60f, FontStyle.Bold);
            AddTextShadow(head);
            instructionBody = Label(card, body, 31, HudPalette.Text, 184f, FontStyle.Normal);
            FitText(instructionBody, 23, 31);
            var noteLabel = Label(card, note ?? string.Empty, 28, new Color(0.58f, 0.88f, 1f), 64f, FontStyle.Bold);
            FitText(noteLabel, 22, 28);
            instructionError = Label(card, string.Empty, 29, new Color(1f, 0.55f, 0.35f), 66f, FontStyle.Bold);
            FitText(instructionError, 22, 29);
            Spacer(col, 1f);
            int first = extra.Length > 1 ? 1 : 0;
            if (first == 1) Button(col, extra[0].text, extra[0].action != null ? HudPalette.Safe : HudPalette.WithAlpha(HudPalette.Neutral, 0.55f), 108f, extra[0].action);
            var bottom = ButtonRow(col, 92f);
            for (int i = first; i < extra.Length; i++) Button(bottom, extra[i].text, HudPalette.Neutral, 92f, extra[i].action);
            if (onQuit != null) Button(bottom, VN.QuitButton, HudPalette.Neutral, 92f, onQuit);
        }

        public void ShowResult(DrillResult r, Action onQuiz, Action onRetry, Action onHome)
        {
            var col = NewScreen(Dark, 42f, 14f);

            // Header score card with real star icons (avoids missing Unicode star glyphs on Android).
            var header = NewCard(col, string.IsNullOrEmpty(r.Reason) ? 330f : 386f);
            header.GetComponent<Image>().color = HudPalette.PanelStrong;
            var status = Label(header, r.Passed ? VN.PassTitle : VN.FailTitle, 72, r.Passed ? HudPalette.Safe : HudPalette.Danger, 86f, FontStyle.Bold);
            AddTextShadow(status);
            var scoreText = Label(header, Mathf.RoundToInt(r.Score) + " / 100", 88, HudPalette.Text, 102f, FontStyle.Bold);
            AddTextShadow(scoreText);
            AddStarRow(header, r.Stars, 78f);
            if (!string.IsNullOrEmpty(r.Reason))
            {
                var reason = Label(header, r.Reason, 32, Amber, 56f, FontStyle.Bold);
                FitText(reason, 24, 32);
            }

            // Compact metrics card.
            var statsCard = NewCard(col, 152f);
            statsCard.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.Panel, 0.85f);
            string stats =
                VN.TimeLabel + ": " + DrillRules.FormatClock(Mathf.FloorToInt(r.Seconds)) + "   ·   " +
                VN.MinAirLabel + ": " + Mathf.RoundToInt(r.MinAir * 100f) + "%\n" +
                VN.HazardLabel + ": " + r.HazardContacts + "   ·   " + VN.WrongLabel + ": " + r.WrongActions + "   ·   " +
                VN.FpsLabel + ": " + Mathf.RoundToInt(r.FpsAverage) + "/" + Mathf.RoundToInt(r.FpsMin);
            var statsLabel = Label(statsCard, stats, 29, HudPalette.TextDim, 114f, FontStyle.Normal);
            FitText(statsLabel, 22, 29);

            // Checklist rows with clear Check/Cross icons.
            if (r.Actions.Count > 0)
            {
                var listCard = NewCard(col, Mathf.Clamp(r.Actions.Count * 66f + 36f, 120f, 560f));
                listCard.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.PanelStrong, 0.9f);
                foreach (var a in r.Actions)
                {
                    AddChecklistRow(listCard, a.Good, a.Text, 56f);
                }
            }

            Spacer(col, 1f);
            Button(col, VN.QuizButton, HudPalette.Info, 118f, onQuiz);
            var row = ButtonRow(col, 104f);
            Button(row, VN.RetryButton, HudPalette.Danger, 104f, onRetry);
            Button(row, VN.HomeButton, HudPalette.Neutral, 104f, onHome);
        }

        public void ShowQuestion(int index, int total, string question, string[] options, Action<int> onPick)
        {
            var col = NewScreen(Dark, 48f, 18f);

            // Header + progress bar so learner sees quiz progress clearly.
            var head = Label(col, string.Format(VN.QuizTitleFormat, index + 1, total), 40, Amber, 58f, FontStyle.Bold);
            AddTextShadow(head);
            var progRow = NewRect(col, "QuizProgress");
            progRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
            var progBg = NewImage(progRow, "Bg", HudPalette.Panel);
            progBg.sprite = HudSprites.Rounded;
            progBg.type = Image.Type.Sliced;
            progBg.pixelsPerUnitMultiplier = 3f;
            var progClip = NewRect(progRow, "Clip");
            Stretch(progClip);
            progClip.gameObject.AddComponent<RectMask2D>();
            var progFill = NewImage(progClip, "Fill", Amber);
            progFill.sprite = HudSprites.Rounded;
            progFill.type = Image.Type.Sliced;
            progFill.pixelsPerUnitMultiplier = 3f;
            progFill.rectTransform.anchorMax = new Vector2(total > 0 ? Mathf.Clamp01((index + 1f) / total) : 1f, 1f);

            // Question card.
            var qCard = NewCard(col, 260f);
            qCard.GetComponent<Image>().color = HudPalette.PanelStrong;
            var qText = Label(qCard, question, 38, HudPalette.Text, 220f, FontStyle.Bold);
            FitText(qText, 26, 38);

            // Left-aligned lettered option buttons (A, B, C, D) for quick reading & easy thumb tapping.
            string[] letters = { "A", "B", "C", "D", "E", "F" };
            for (int i = 0; i < options.Length; i++)
            {
                int picked = i;
                string prefix = (i < letters.Length ? letters[i] : (i + 1).ToString()) + ".  ";
                var b = Button(col, prefix + options[i], HudPalette.Info, 154f, () => onPick(picked));
                var txt = b.GetComponentInChildren<Text>();
                txt.alignment = TextAnchor.MiddleLeft;
                txt.rectTransform.offsetMin = new Vector2(34f, 12f);
                txt.rectTransform.offsetMax = new Vector2(-28f, -12f);
                txt.fontStyle = FontStyle.Bold;
                FitText(txt, 25, 33);
            }
            Spacer(col, 1f);
        }

        public void ShowAnswer(bool correct, string correctOption, string explanation, bool isLast, Action onNext)
        {
            var col = NewScreen(Dark, 52f, 22f);
            Spacer(col, 0.35f);

            // Status badge card.
            var badge = NewCard(col, 220f);
            badge.GetComponent<Image>().color = HudPalette.WithAlpha(correct ? HudPalette.Safe : HudPalette.Danger, 0.22f);
            var iconRow = NewRect(badge, "IconRow");
            iconRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;
            var iconRt = NewRect(iconRow, "Icon");
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(76f, 76f);
            var iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.sprite = correct ? HudSprites.Check : HudSprites.Cross;
            iconImg.color = correct ? HudPalette.Safe : HudPalette.Danger;
            iconImg.raycastTarget = false;
            var title = Label(badge, correct ? VN.QuizCorrect : VN.QuizWrong, 64, correct ? new Color(0.4f, 0.95f, 0.55f) : new Color(1f, 0.48f, 0.42f), 88f, FontStyle.Bold);
            AddTextShadow(title);

            // Correct answer card.
            var ansCard = NewCard(col, 200f);
            ansCard.GetComponent<Image>().color = HudPalette.PanelStrong;
            var ansText = Label(ansCard, VN.QuizAnswerPrefix + correctOption, 35, HudPalette.Text, 160f, FontStyle.Bold);
            FitText(ansText, 25, 35);

            // Explanation card.
            if (!string.IsNullOrEmpty(explanation))
            {
                var expCard = NewCard(col, 300f);
                expCard.GetComponent<Image>().color = HudPalette.WithAlpha(HudPalette.Panel, 0.85f);
                var expText = Label(expCard, explanation, 32, HudPalette.TextDim, 260f, FontStyle.Normal);
                FitText(expText, 24, 32);
            }

            Spacer(col, 1f);
            Button(col, isLast ? VN.FinishQuizButton : VN.NextButton, HudPalette.Info, 136f, onNext);
        }

        public void ShowQuizSummary(int correct, int total, Action onRetry, Action onHome)
        {
            var col = NewScreen(Dark, 56f, 26f);
            Spacer(col, 0.8f);
            var card = NewCard(col, 420f);
            card.GetComponent<Image>().color = HudPalette.PanelStrong;
            var head = Label(card, VN.QuizSummaryTitle, 56, HudPalette.Text, 96f, FontStyle.Bold);
            AddTextShadow(head);
            int stars = total > 0 ? Mathf.Clamp(Mathf.RoundToInt(3f * correct / total), 0, 3) : 0;
            AddStarRow(card, stars, 92f);
            var summary = Label(card, string.Format(VN.QuizSummaryFormat, correct, total), 50, Amber, 110f, FontStyle.Bold);
            AddTextShadow(summary);
            Spacer(col, 1f);
            Button(col, VN.RetryButton, HudPalette.Info, 132f, onRetry);
            Button(col, VN.HomeButton, HudPalette.Neutral, 120f, onHome);
        }

        public void Clear()
        {
            if (screen != null) UnityEngine.Object.Destroy(screen);
            screen = null;
            buttons.Clear();
            actionPanel = null;
            actionKey = null;
            actionObjects.Clear();
            holdButtons.Clear();
            keypad = null;
            keypadDisplay = null;
            keypadBuffer = string.Empty;
            guideArrow = null;
            guideArrowImage = null;
            guideLabel = null;
            guideRow = null;
            hudTimer = null;
            hudHint = null;
            hudFps = null;
            hudPerf = null;
            airFill = null;
            instructionBody = null;
            instructionError = null;
            bigLabel = null;
            SetVignette(0f);
            SetHeat(0f);
        }

        // ---------- building blocks ----------

        RectTransform NewScreen(Color background, float padding, float spacing)
        {
            Clear();
            var rt = NewRect(safeRoot, "Screen");
            Stretch(rt);
            screen = rt.gameObject;
            if (background.a > 0f)
            {
                var bg = NewImage(rt, "Background", background);
                Stretch(bg.rectTransform);
            }
            var col = NewRect(rt, "Column");
            Stretch(col);
            var layout = col.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return col;
        }

        RectTransform NewCard(RectTransform parent, float height)
        {
            var card = NewRect(parent, "Card");
            var img = card.gameObject.AddComponent<Image>();
            img.sprite = HudSprites.Rounded;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.4f;
            img.color = HudPalette.Bar;
            img.raycastTarget = false;
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 18, 18);
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return card;
        }

        Text Label(RectTransform parent, string text, int size, Color color, float height, FontStyle style)
        {
            var rt = NewRect(parent, "Text");
            var t = rt.gameObject.AddComponent<Text>();
            SetupText(t, text, size, color, TextAnchor.MiddleCenter, style);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height * 0.6f;
            return t;
        }

        /// <summary>A horizontal row of equal buttons that never grows taller than <paramref name="height"/>.</summary>
        RectTransform ButtonRow(RectTransform parent, float height)
        {
            var row = NewRect(parent, "ButtonRow");
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 14f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            // Without this the row takes a share of the free space (force-expand reports it as flexible) and the buttons balloon.
            le.flexibleHeight = 0f;
            return row;
        }

        void Spacer(RectTransform parent, float flexible)
        {
            var rt = NewRect(parent, "Spacer");
            rt.gameObject.AddComponent<LayoutElement>().flexibleHeight = flexible;
        }

        RectTransform Button(RectTransform parent, string text, Color color, float height, Action onClick)
        {
            var rt = NewRect(parent, "Button");
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = HudSprites.Rounded;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.5f;
            img.color = color;
            if (onClick == null) img.color = color * new Color(0.8f, 0.8f, 0.8f, 1f);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = Mathf.Max(88f, height);
            le.flexibleHeight = 0f;
            var label = AbsoluteText(rt, text, height < 110f ? 34 : 40, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.offsetMin = new Vector2(20f, 6f);
            label.rectTransform.offsetMax = new Vector2(-20f, -6f);
            AddTextShadow(label);
            buttons.Add(new TapButton { Rect = rt, Action = onClick });
            return rt;
        }

        RectTransform AbsoluteButton(RectTransform parent, string text, Color color, Vector2 anchorMin, Vector2 anchorMax, Action onClick)
        {
            var rt = NewRect(parent, "Button");
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = HudSprites.Rounded;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.6f;
            img.color = color;
            buttons.Add(new TapButton { Rect = rt, Action = onClick });
            var label = AbsoluteText(rt, text, 38, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);
            AddTextShadow(label);
            return rt;
        }

        Text AbsoluteText(RectTransform parent, string text, int size, Color color, Vector2 anchorMin, Vector2 anchorMax, TextAnchor anchor, FontStyle style)
        {
            var rt = NewRect(parent, "Text");
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var t = rt.gameObject.AddComponent<Text>();
            SetupText(t, text, size, color, anchor, style);
            return t;
        }

        void SetupText(Text t, string text, int size, Color color, TextAnchor anchor, FontStyle style)
        {
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
        }

        void AddStarRow(RectTransform parent, int count, float size)
        {
            var row = NewRect(parent, "Stars");
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 20f;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = false;
            h.childControlHeight = false;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = size + 12f;
            for (int i = 0; i < 3; i++)
            {
                var s = NewRect(row, "Star" + i);
                s.sizeDelta = new Vector2(size, size);
                var img = s.gameObject.AddComponent<Image>();
                img.sprite = HudSprites.Star;
                img.color = i < count ? HudPalette.Warn : HudPalette.WithAlpha(HudPalette.TextDim, 0.22f);
                img.raycastTarget = false;
            }
        }

        void AddChecklistRow(RectTransform parent, bool good, string text, float height)
        {
            var row = NewRect(parent, "CheckRow");
            var bg = row.gameObject.AddComponent<Image>();
            bg.sprite = HudSprites.Rounded;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 2.2f;
            bg.color = HudPalette.WithAlpha(good ? HudPalette.Safe : HudPalette.Danger, 0.14f);
            bg.raycastTarget = false;
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var icon = NewRect(row, "Icon");
            icon.anchorMin = new Vector2(0f, 0.5f);
            icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0f, 0.5f);
            icon.anchoredPosition = new Vector2(14f, 0f);
            icon.sizeDelta = new Vector2(36f, 36f);
            var iconImg = icon.gameObject.AddComponent<Image>();
            iconImg.sprite = good ? HudSprites.Check : HudSprites.Cross;
            iconImg.color = good ? HudPalette.Safe : HudPalette.Danger;
            iconImg.raycastTarget = false;

            var label = AbsoluteText(row, text, 29, HudPalette.Text, Vector2.zero, Vector2.one, TextAnchor.MiddleLeft, FontStyle.Normal);
            label.rectTransform.offsetMin = new Vector2(62f, 4f);
            label.rectTransform.offsetMax = new Vector2(-16f, -4f);
            FitText(label, 22, 29);
        }

        static void FitText(Text t, int min, int max)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = max;
            t.fontSize = max;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        static void AddTextShadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.7f);
            s.effectDistance = new Vector2(2f, -2f);
        }

        static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image NewImage(Transform parent, string name, Color color)
        {
            var rt = NewRect(parent, name);
            Stretch(rt);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static RawImage NewRawImage(Transform parent, string name)
        {
            var rt = NewRect(parent, name);
            Stretch(rt);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            return img;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        void ApplySafeArea()
        {
            Rect area = Screen.safeArea;
            appliedSafeArea = area;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            safeRoot.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safeRoot.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safeRoot.offsetMin = Vector2.zero;
            safeRoot.offsetMax = Vector2.zero;
        }
    }
}
