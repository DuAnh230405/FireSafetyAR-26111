using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FireSafety
{
    /// <summary>A button on the new HUD: tap or hold, with a tone (colour meaning) and an optional icon.</summary>
    public struct HudButton
    {
        public string Id;
        public string Text;
        public HudTone Tone;
        public bool Hold;
        public Action OnTap;
        public Sprite Icon;

        public bool IsEmpty => string.IsNullOrEmpty(Id);

        public static HudButton Tap(string id, string text, HudTone tone, Action onTap, Sprite icon = null)
        {
            return new HudButton { Id = id, Text = text, Tone = tone, Hold = false, OnTap = onTap, Icon = icon };
        }

        public static HudButton HoldDown(string id, string text, HudTone tone, Sprite icon = null)
        {
            return new HudButton { Id = id, Text = text, Tone = tone, Hold = true, OnTap = null, Icon = icon };
        }

        public static readonly HudButton None = default;
    }

    /// <summary>What the result card shows.</summary>
    /// <summary>A labelled point on a 3D object in view (a part of the held extinguisher), placed by its screen position.</summary>
    public struct HudPart
    {
        public string Id;
        public string Label;
        public Vector2 Screen;      // screen pixels (Input coordinates)
        public bool Active;         // the part to use now: pulsing ring, brighter label
        public float LabelLift;     // Side 2: how far above the dot, 0 for the default
        public int Side;            // label: 0 chosen by position, -1 left, 1 right of the dot, 2 above it
        public Vector2 Arrow;       // screen direction for a "drag this way" arrow; zero for none
    }

    public sealed class HudResult
    {
        public bool Passed;
        public string Title;        // "ĐẠT" / "KHÔNG ĐẠT"
        public string Subtitle;     // e.g. "Đã dập tắt đám cháy" or the fail reason
        public float Score;
        public int Stars;
        public string TimeText;     // "01:42"
        public string Extra;        // e.g. powder used
        public readonly List<ActionLine> Lines = new List<ActionLine>();
    }

    /// <summary>
    /// The shared HUD of the redesign (one kit for every scenario): a translucent top bar with timer, progress dots and
    /// Exit; a one-line hint toast; small meters; a centre crosshair and guide arrow; one round primary button with a
    /// progress ring in the thumb zone plus up to two secondary buttons; the phone keypad; and the result card.
    /// Built at runtime on its own Screen Space Overlay canvas (1080x1920 reference, safe area). Like DrillScreens it
    /// needs no EventSystem: the caller forwards taps (HandleTap) and asks which hold button is under the finger.
    /// </summary>
    public sealed class DrillHudKit
    {
        // Layout in reference pixels (1080 x 1920, inside the safe area).
        const float TopBarHeight = 190f;
        const float Margin = 32f;
        const float PrimarySize = 236f;
        const float SecondaryHeight = 100f;
        const float SecondaryMinWidth = 300f;
        const float SecondaryMaxWidth = 580f;
        const int MinFont = 34;
        const float HintMinHeight = 110f;
        const float HintMaxHeight = 170f;

        readonly Font font;
        readonly GameObject canvasGo;
        readonly RectTransform safeRoot;
        Rect appliedSafeArea;

        enum Layer
        {
            Hud,
            Keypad,
            Result
        }

        struct TapTarget
        {
            public RectTransform Rect;
            public Action Action;
            public Layer Layer;
        }

        Layer ModalLayer => keypad != null ? Layer.Keypad : resultCard != null ? Layer.Result : Layer.Hud;

        sealed class HoldTarget
        {
            public string Id;
            public RectTransform Rect;
            public Image Ring;       // primary: radial ring
            public RectTransform Bar; // secondary: fill from the left
        }

        sealed class Meter
        {
            public RectTransform Root;
            public RectTransform Fill;
            public Image FillImage;
            public Text Label;
        }

        readonly List<TapTarget> taps = new List<TapTarget>();
        readonly List<HoldTarget> holds = new List<HoldTarget>();
        readonly Dictionary<string, Meter> meters = new Dictionary<string, Meter>();
        readonly List<string> meterOrder = new List<string>();
        readonly List<Image> dots = new List<Image>();

        RectTransform hud;
        Text timer;
        Text title;
        Text stepLabel;
        RectTransform dotRow;
        bool practice;

        RectTransform hintRoot;
        CanvasGroup hintGroup;
        Image hintBg;
        Text hintText;
        float hintAnim = 1f;
        bool hintSizeDirty;

        RectTransform meterRow;

        RectTransform crosshair;
        Image crosshairRing;
        Image crosshairDot;
        Text crosshairLabel;
        RectTransform crosshairPill;

        RectTransform guide;
        Image guideArrow;
        Text guideLabel;
        RectTransform guidePill;

        RectTransform partLayer;
        readonly List<PartWidget> parts = new List<PartWidget>();
        readonly List<Rect> placed = new List<Rect>();

        sealed class PartWidget
        {
            public string Id;
            public RectTransform Root;
            public Image Dot;
            public RectTransform Ring;
            public Image RingImage;
            public RectTransform Pill;
            public Text Label;
            public RectTransform Arrow;
            public bool Active;
            public Vector2 ArrowDir;
        }

        RectTransform actionRoot;
        string actionKey;

        GameObject keypad;
        Text keypadDisplay;
        string keypadBuffer = string.Empty;
        Action<string> onDial;

        GameObject resultCard;
        float time;

        /// <summary>Called after a HUD button or keypad digit was tapped (sound and vibration).</summary>
        public Action Tapped;

        public bool Visible => hud != null;
        public bool KeypadOpen => keypad != null;
        public bool ResultOpen => resultCard != null;

        public DrillHudKit(Transform parent, Font font, int sortingOrder = 12)
        {
            this.font = font;
            canvasGo = new GameObject("DrillHudKit", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            // Match the width: the layout is drawn on a 1080-wide canvas on every phone; taller phones just get more height.
            scaler.matchWidthOrHeight = 0f;

            safeRoot = NewRect(canvasGo.transform, "SafeArea");
            Stretch(safeRoot);
            ApplySafeArea();
        }

        public void Destroy()
        {
            if (canvasGo != null) UnityEngine.Object.Destroy(canvasGo);
        }

        // ---------- Show / hide ----------

        /// <summary>Builds the drill HUD. In practice mode the current step's name shows under the dots; in test mode only the dots.</summary>
        public void Show(string scenarioTitle, bool practiceMode, Action onExit)
        {
            Hide();
            practice = practiceMode;
            hud = NewRect(safeRoot, "Hud");
            Stretch(hud);
            BuildTopBar(scenarioTitle, onExit);
            BuildHint();
            BuildMeters();
            BuildCrosshair();
            BuildGuide();
            partLayer = NewRect(hud, "Parts");
            Stretch(partLayer);
            actionRoot = NewRect(hud, "Actions");
            Stretch(actionRoot);
        }

        public void Hide()
        {
            HideKeypad();
            HideResult();
            if (hud != null) UnityEngine.Object.Destroy(hud.gameObject);
            hud = null;
            taps.RemoveAll(t => t.Layer == Layer.Hud);
            holds.Clear();
            meters.Clear();
            meterOrder.Clear();
            dots.Clear();
            parts.Clear();
            partLayer = null;
            actionKey = null;
        }

        // ---------- Per frame ----------

        public void Tick(float dt)
        {
            time += dt;
            if (hintSizeDirty) FitHintHeight();
            TickSign(dt);
            AnimateParts();
            if (Screen.safeArea != appliedSafeArea) ApplySafeArea();
            if (hintGroup != null && hintAnim < 1f)
            {
                hintAnim = Mathf.Min(1f, hintAnim + dt / 0.2f);
                float e = 1f - (1f - hintAnim) * (1f - hintAnim);
                hintGroup.alpha = e;
                hintRoot.anchoredPosition = new Vector2(0f, -(TopBarHeight + 16f) + (1f - e) * 24f);
            }
        }

        // ---------- Top bar ----------

        void BuildTopBar(string scenarioTitle, Action onExit)
        {
            var bar = NewRect(hud, "TopBar");
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(0f, TopBarHeight);
            bar.anchoredPosition = Vector2.zero;
            AddImage(bar, HudPalette.Bar, null);
            // Same panel continues above the safe area (status bar, notch) so the bar has no gap at the top.
            var bleed = NewRect(bar, "TopBleed");
            bleed.anchorMin = new Vector2(0f, 1f);
            bleed.anchorMax = new Vector2(1f, 1f);
            bleed.pivot = new Vector2(0.5f, 0f);
            bleed.sizeDelta = new Vector2(400f, 400f);
            bleed.anchoredPosition = Vector2.zero;
            AddImage(bleed, HudPalette.Bar, null);

            // Exit: neutral grey, never red (red means a dangerous action).
            var exit = NewRect(bar, "Exit");
            Place(exit, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(Margin, 0f), new Vector2(170f, 110f), new Vector2(0f, 0.5f));
            var exitBg = AddImage(exit, HudPalette.WithAlpha(HudPalette.Neutral, 0.9f), HudSprites.Rounded);
            exitBg.type = Image.Type.Sliced;
            var exitIcon = NewRect(exit, "Icon");
            Place(exitIcon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(44f, 44f), new Vector2(0f, 0.5f));
            AddImage(exitIcon, HudPalette.Text, HudSprites.Cross);
            var exitText = NewText(exit, "Thoát", MinFont, HudPalette.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            exitText.rectTransform.offsetMin = new Vector2(70f, 0f);
            AddTap(exit, onExit);

            title = NewText(bar, scenarioTitle ?? string.Empty, 30, HudPalette.TextDim, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(560f, 50f), new Vector2(0.5f, 1f));
            FitText(title, 24, 30);
            AddShadow(title);

            dotRow = NewRect(bar, "Dots");
            Place(dotRow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(580f, 30f), new Vector2(0.5f, 1f));

            stepLabel = NewText(bar, string.Empty, MinFont, HudPalette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(stepLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(580f, 56f), new Vector2(0.5f, 1f));
            AddShadow(stepLabel);

            timer = NewText(bar, "00:00", 60, HudPalette.Text, TextAnchor.MiddleRight, FontStyle.Bold);
            Place(timer.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-Margin, 0f), new Vector2(200f, 90f), new Vector2(1f, 0.5f));
            AddShadow(timer);
        }

        /// <summary>Shows the time left (or elapsed). Amber when <paramref name="warn"/>.</summary>
        public void SetTimer(int seconds, bool warn)
        {
            if (timer == null) return;
            string s = DrillRules.FormatClock(seconds);
            if (timer.text != s) timer.text = s;
            timer.color = warn ? HudPalette.Warn : HudPalette.Text;
        }

        /// <summary>Progress dots: <paramref name="done"/> filled out of <paramref name="total"/>, the next one ringed.</summary>
        public void SetProgress(int done, int total, string currentStep)
        {
            if (dotRow == null) return;
            total = Mathf.Max(0, total);
            if (dots.Count != total)
            {
                foreach (var d in dots) if (d != null) UnityEngine.Object.Destroy(d.gameObject);
                dots.Clear();
                const float size = 26f, gap = 18f;
                float width = total * size + Mathf.Max(0, total - 1) * gap;
                for (int i = 0; i < total; i++)
                {
                    var rt = NewRect(dotRow, "Dot");
                    Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-width / 2f + size / 2f + i * (size + gap), 0f), new Vector2(size, size));
                    dots.Add(AddImage(rt, HudPalette.Text, HudSprites.Circle));
                }
            }
            for (int i = 0; i < dots.Count; i++)
            {
                bool isDone = i < done;
                bool isNext = i == done;
                dots[i].sprite = isDone ? HudSprites.Circle : HudSprites.DotRing;
                dots[i].color = isDone ? HudPalette.Safe : isNext ? HudPalette.Text : HudPalette.WithAlpha(HudPalette.TextDim, 0.6f);
                dots[i].rectTransform.localScale = Vector3.one * (isNext ? 1.25f : 1f);
            }
            string label = practice ? (currentStep ?? string.Empty) : string.Empty;
            if (stepLabel.text != label) stepLabel.text = label;
        }

        // ---------- Hint toast ----------

        void BuildHint()
        {
            hintRoot = NewRect(hud, "Hint");
            Place(hintRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(TopBarHeight + 16f)), new Vector2(1080f - 2f * Margin, HintMinHeight), new Vector2(0.5f, 1f));
            hintGroup = hintRoot.gameObject.AddComponent<CanvasGroup>();
            hintGroup.blocksRaycasts = false;
            hintGroup.interactable = false;
            hintBg = AddImage(hintRoot, HudPalette.PanelStrong, HudSprites.Rounded);
            hintBg.type = Image.Type.Sliced;
            hintText = NewText(hintRoot, string.Empty, 36, HudPalette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            hintText.rectTransform.offsetMin = new Vector2(28f, 12f);
            hintText.rectTransform.offsetMax = new Vector2(-28f, -12f);
            hintText.lineSpacing = 1.05f;
            hintRoot.gameObject.SetActive(false);
        }

        /// <summary>One- or two-line hint, starting with a verb. Fades in when the text changes; empty hides it.</summary>
        public void SetHint(string text, HudTone tone)
        {
            if (hintRoot == null) return;
            bool show = !string.IsNullOrEmpty(text);
            if (hintRoot.gameObject.activeSelf != show)
            {
                hintRoot.gameObject.SetActive(show);
                LayoutMeterRow();
            }
            if (!show) return;
            if (hintText.text != text)
            {
                hintText.text = text;
                hintAnim = 0f;
                hintGroup.alpha = 0f;
                hintSizeDirty = true;
                FitHintHeight();
            }
            // Info hints sit on the dark panel; warnings and dangers fill with their colour.
            bool filled = tone == HudTone.Warn || tone == HudTone.Danger;
            hintBg.color = filled ? HudPalette.WithAlpha(HudPalette.For(tone), 0.95f) : HudPalette.PanelStrong;
            hintText.color = filled ? HudPalette.TextOn(tone) : HudPalette.Text;
        }

        /// <summary>Grows the hint box for a long hint (up to three lines) and moves the meters below it. Waits until the layout has a width.</summary>
        void FitHintHeight()
        {
            if (hintText == null) return;
            if (hintText.rectTransform.rect.width < 100f) return;
            hintSizeDirty = false;
            float h = Mathf.Clamp(hintText.preferredHeight + 28f, HintMinHeight, HintMaxHeight);
            if (!Mathf.Approximately(h, hintRoot.sizeDelta.y))
            {
                hintRoot.sizeDelta = new Vector2(hintRoot.sizeDelta.x, h);
                LayoutMeterRow();
            }
        }

        // ---------- Meters ----------

        void BuildMeters()
        {
            meterRow = NewRect(hud, "Meters");
            Place(meterRow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(TopBarHeight + 16f)), new Vector2(1080f - 2f * Margin, 60f), new Vector2(0.5f, 1f));
            BuildSign();
            LayoutMeterRow();
        }

        // ---------- Sign pop-up ----------

        RectTransform signRoot;
        CanvasGroup signGroup;
        Text signTitle, signText;
        float signTime, signFor;

        /// <summary>A pop-up under the meters for what the learner would smell or feel. It moves with them, never takes touches, and leaves by itself.</summary>
        void BuildSign()
        {
            signRoot = NewRect(meterRow, "Sign");
            Place(signRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -18f), new Vector2(860f, 132f), new Vector2(0.5f, 1f));
            signGroup = signRoot.gameObject.AddComponent<CanvasGroup>();
            signGroup.blocksRaycasts = false;
            signGroup.interactable = false;
            var bg = AddImage(signRoot, HudPalette.PanelStrong, HudSprites.Rounded);
            bg.type = Image.Type.Sliced;
            var bar = NewRect(signRoot, "Bar");
            Place(bar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(10f, 88f), new Vector2(0f, 0.5f));
            AddImage(bar, HudPalette.Warn, null);
            signTitle = NewText(signRoot, string.Empty, 28, HudPalette.Warn, TextAnchor.UpperLeft, FontStyle.Bold);
            signTitle.rectTransform.offsetMin = new Vector2(56f, 0f);
            signTitle.rectTransform.offsetMax = new Vector2(-24f, -16f);
            signText = NewText(signRoot, string.Empty, 38, HudPalette.Text, TextAnchor.LowerLeft, FontStyle.Bold);
            signText.rectTransform.offsetMin = new Vector2(56f, 18f);
            signText.rectTransform.offsetMax = new Vector2(-24f, -48f);
            FitText(signText, 28, 38);
            signRoot.gameObject.SetActive(false);
        }

        public void ShowSign(string heading, string text, float seconds)
        {
            if (signRoot == null || string.IsNullOrEmpty(text)) return;
            signTitle.text = heading;
            signText.text = text;
            signTime = 0f;
            signFor = seconds;
            signGroup.alpha = 0f;
            signRoot.gameObject.SetActive(true);
        }

        void TickSign(float dt)
        {
            if (signRoot == null || !signRoot.gameObject.activeSelf) return;
            signTime += dt;
            if (signTime >= signFor)
            {
                signRoot.gameObject.SetActive(false);
                return;
            }
            float shown = Mathf.Clamp01(Mathf.Min(signTime / 0.25f, (signFor - signTime) / 0.4f));
            signGroup.alpha = shown;
            signRoot.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, shown);
        }

        /// <summary>Meters sit right under the hint box, or under the top bar when there is no hint.</summary>
        void LayoutMeterRow()
        {
            if (meterRow == null) return;
            float y = TopBarHeight + 16f;
            if (hintRoot != null && hintRoot.gameObject.activeSelf) y += hintRoot.sizeDelta.y + 14f;
            meterRow.anchoredPosition = new Vector2(0f, -y);
        }

        /// <summary>Adds or updates a small labelled bar (KHÍ THỞ, BỘT, LỬA). Up to three sit side by side under the hint.</summary>
        public void SetMeter(string id, string label, float value01, HudTone tone)
        {
            if (meterRow == null || string.IsNullOrEmpty(id)) return;
            if (!meters.TryGetValue(id, out Meter m))
            {
                m = new Meter();
                m.Root = NewRect(meterRow, "Meter_" + id);
                var bg = AddImage(m.Root, HudPalette.Panel, HudSprites.Rounded);
                bg.type = Image.Type.Sliced;
                bg.pixelsPerUnitMultiplier = 2f;
                var clip = NewRect(m.Root, "Clip");
                Stretch(clip);
                clip.gameObject.AddComponent<RectMask2D>();
                m.Fill = NewRect(clip, "Fill");
                Stretch(m.Fill);
                m.FillImage = AddImage(m.Fill, HudPalette.For(tone), HudSprites.Rounded);
                m.FillImage.type = Image.Type.Sliced;
                m.FillImage.pixelsPerUnitMultiplier = 2f;
                m.Label = NewText(m.Root, label, MinFont, HudPalette.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                m.Label.rectTransform.offsetMin = new Vector2(22f, 0f);
                var shadow = m.Label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
                shadow.effectDistance = new Vector2(2f, -2f);
                meters[id] = m;
                meterOrder.Add(id);
                LayoutMeters();
            }
            m.Fill.anchorMax = new Vector2(Mathf.Clamp01(value01), 1f);
            m.FillImage.color = HudPalette.For(tone);
            if (m.Label.text != label) m.Label.text = label;
        }

        public void RemoveMeter(string id)
        {
            if (!meters.TryGetValue(id, out Meter m)) return;
            if (m.Root != null) UnityEngine.Object.Destroy(m.Root.gameObject);
            meters.Remove(id);
            meterOrder.Remove(id);
            LayoutMeters();
        }

        void LayoutMeters()
        {
            int n = meterOrder.Count;
            if (n == 0) return;
            const float gap = 16f;
            for (int i = 0; i < n; i++)
            {
                var rt = meters[meterOrder[i]].Root;
                float w = 1f / n;
                rt.anchorMin = new Vector2(i * w, 0f);
                rt.anchorMax = new Vector2((i + 1) * w, 1f);
                rt.offsetMin = new Vector2(i == 0 ? 0f : gap / 2f, 0f);
                rt.offsetMax = new Vector2(i == n - 1 ? 0f : -gap / 2f, 0f);
            }
        }

        // ---------- Crosshair and guide ----------

        void BuildCrosshair()
        {
            crosshair = NewRect(hud, "Crosshair");
            Place(crosshair, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 130f));
            crosshairRing = AddImage(crosshair, HudPalette.Text, HudSprites.Ring);
            var dot = NewRect(crosshair, "Dot");
            Place(dot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18f, 18f));
            crosshairDot = AddImage(dot, HudPalette.Text, HudSprites.Circle);
            crosshairLabel = PillLabel(crosshair, new Vector2(0f, -16f), MinFont, out crosshairPill);
            crosshair.gameObject.SetActive(false);
        }

        /// <summary>Centre crosshair: green when the aim is right, amber with a short correction otherwise (the hint above says what to do; this says how to fix the aim).</summary>
        public void SetCrosshair(bool visible, bool good, string label)
        {
            if (crosshair == null) return;
            if (crosshair.gameObject.activeSelf != visible) crosshair.gameObject.SetActive(visible);
            if (!visible) return;
            Color c = good ? HudPalette.Safe : HudPalette.Warn;
            crosshairRing.color = c;
            crosshairDot.color = c;
            float pulse = good ? 1f : 1f + 0.06f * Mathf.Sin(time * 8f);
            crosshair.localScale = Vector3.one * pulse;
            string text = label ?? string.Empty;
            if (crosshairLabel.text != text) SetPillText(crosshairLabel, crosshairPill, text);
            crosshairLabel.color = good ? HudPalette.Text : HudPalette.Warn;
        }

        void BuildGuide()
        {
            guide = NewRect(hud, "Guide");
            Place(guide, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(170f, 170f));
            var arrowRt = NewRect(guide, "Arrow");
            Stretch(arrowRt);
            guideArrow = AddImage(arrowRt, HudPalette.Info, HudSprites.Arrow);
            var outline = guideArrow.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.5f);
            outline.effectDistance = new Vector2(3f, -3f);
            guideLabel = PillLabel(guide, new Vector2(0f, -12f), 36, out guidePill);
            guide.gameObject.SetActive(false);
        }

        /// <summary>Guide arrow turned by <paramref name="angleDegrees"/> (0 = ahead, positive = right). Blue: guidance. Hidden on arrival, label stays.</summary>
        public void SetGuide(bool visible, float angleDegrees, string label, bool arrived)
        {
            if (guide == null) return;
            if (guide.gameObject.activeSelf != visible) guide.gameObject.SetActive(visible);
            if (!visible) return;
            guideArrow.gameObject.SetActive(!arrived);
            guideArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angleDegrees);
            // Facing the right way already: fade, so the arrow does not cover the thing it points at.
            float off = Mathf.Clamp01((Mathf.Abs(angleDegrees) - 8f) / 20f);
            guideArrow.color = HudPalette.WithAlpha(HudPalette.Info, Mathf.Lerp(0.25f, 1f, off));
            string text = label ?? string.Empty;
            if (guideLabel.text != text) SetPillText(guideLabel, guidePill, text);
            guideLabel.color = arrived ? new Color(0.45f, 0.92f, 0.6f) : HudPalette.Text;
        }

        // ---------- Parts of an object in view ----------

        /// <summary>
        /// Shows a dot and a label on each part (screen positions from the 3D object, updated every frame).
        /// The active part pulses and can carry a drag arrow. Pass null or an empty list to hide them.
        /// </summary>
        public void SetParts(IList<HudPart> list)
        {
            if (partLayer == null) return;
            int n = list != null ? list.Count : 0;
            while (parts.Count < n) parts.Add(BuildPart());
            if (n == 0 && parts.Count == 0) return;
            placed.Clear();
            for (int i = 0; i < parts.Count; i++)
            {
                var w = parts[i];
                bool show = i < n && OnScreen(list[i].Screen);
                if (w.Root.gameObject.activeSelf != show) w.Root.gameObject.SetActive(show);
                if (!show) continue;
                HudPart p = list[i];
                w.Id = p.Id;
                w.Active = p.Active;
                w.ArrowDir = p.Arrow;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(partLayer, p.Screen, null, out Vector2 local);
                w.Root.anchoredPosition = local;
                w.Dot.color = p.Active ? HudPalette.Warn : HudPalette.Text;
                w.RingImage.color = p.Active ? HudPalette.Warn : HudPalette.WithAlpha(HudPalette.Text, 0.55f);
                if (w.Label.text != p.Label) SetPillText(w.Label, w.Pill, p.Label);
                w.Label.color = p.Active ? HudPalette.Warn : HudPalette.Text;

                // Label beside the dot, on the outer side, pushed down if it would cover an earlier label.
                // Outer side first; switch sides if the label would run off the screen edge, and as a last resort slide it in.
                Vector2 size = w.Pill.sizeDelta;
                float halfW = partLayer.rect.width * 0.5f - 12f;
                bool left = p.Side == -1 || p.Side == 1 ? p.Side < 0 : local.x < 0f;
                if (left && local.x - 56f - size.x < -halfW) left = false;
                else if (!left && local.x + 56f + size.x > halfW) left = true;
                w.Pill.pivot = new Vector2(left ? 1f : 0f, 0.5f);
                float dx = left ? -56f : 56f;
                if (left) dx += Mathf.Max(0f, -halfW - (local.x + dx - size.x));
                else dx -= Mathf.Max(0f, local.x + dx + size.x - halfW);
                float dy = 0f;
                if (p.Side == 2)
                {
                    w.Pill.pivot = new Vector2(0f, 0.5f);
                    left = false;
                    dx = Mathf.Clamp(local.x - size.x * 0.5f, -halfW, halfW - size.x) - local.x;
                    dy = p.LabelLift > 0f ? p.LabelLift : 205f;
                }
                for (int guard = 0; guard < 6; guard++)
                {
                    Rect r = new Rect(local.x + dx - (left ? size.x : 0f), local.y + dy - size.y / 2f, size.x, size.y);
                    bool hit = false;
                    foreach (var q in placed)
                    {
                        if (!q.Overlaps(r)) continue;
                        dy = q.yMin - local.y - size.y / 2f - 8f;
                        hit = true;
                        break;
                    }
                    if (!hit)
                    {
                        placed.Add(r);
                        break;
                    }
                }
                w.Pill.anchoredPosition = new Vector2(dx, dy);

                bool arrow = p.Active && p.Arrow.sqrMagnitude > 0.0001f;
                if (w.Arrow.gameObject.activeSelf != arrow) w.Arrow.gameObject.SetActive(arrow);
                if (arrow)
                {
                    Vector2 dir = p.Arrow.normalized;
                    // The arrow sprite points up; turn it to the drag direction.
                    w.Arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
                }
            }
        }

        /// <summary>Id of the shown part whose dot or label is under the point (generous radius for a finger), or null.</summary>
        public string PartAt(Vector2 screenPoint)
        {
            if (partLayer == null || keypad != null || resultCard != null) return null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(partLayer, screenPoint, null, out Vector2 local);
            string best = null;
            float bestDist = 170f;
            foreach (var w in parts)
            {
                if (!w.Root.gameObject.activeSelf) continue;
                float d = Vector2.Distance(local, w.Root.anchoredPosition);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = w.Id;
                }
            }
            if (best != null) return best;
            foreach (var w in parts)
            {
                if (w.Root.gameObject.activeSelf && w.Pill.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(w.Pill, screenPoint, null)) return w.Id;
            }
            return null;
        }

        PartWidget BuildPart()
        {
            var w = new PartWidget();
            w.Root = NewRect(partLayer, "Part");
            Place(w.Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1f, 1f));
            w.Ring = NewRect(w.Root, "Ring");
            Place(w.Ring, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86f, 86f));
            w.RingImage = AddImage(w.Ring, HudPalette.Text, HudSprites.Ring);
            var dot = NewRect(w.Root, "Dot");
            Place(dot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));
            w.Dot = AddImage(dot, HudPalette.Text, HudSprites.Circle);
            var outline = w.Dot.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.6f);
            outline.effectDistance = new Vector2(2f, -2f);
            w.Arrow = NewRect(w.Root, "Arrow");
            Place(w.Arrow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90f, 90f));
            var arrowImg = AddImage(w.Arrow, HudPalette.Warn, HudSprites.Arrow);
            var aOutline = arrowImg.gameObject.AddComponent<Outline>();
            aOutline.effectColor = new Color(0f, 0f, 0f, 0.5f);
            aOutline.effectDistance = new Vector2(3f, -3f);
            w.Arrow.gameObject.SetActive(false);
            w.Pill = NewRect(w.Root, "LabelPill");
            Place(w.Pill, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 58f), new Vector2(0f, 0.5f));
            var bg = AddImage(w.Pill, HudPalette.WithAlpha(HudPalette.PanelStrong, 0.85f), HudSprites.Rounded);
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 1.6f;
            w.Label = NewText(w.Pill, string.Empty, 32, HudPalette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            w.Label.horizontalOverflow = HorizontalWrapMode.Overflow;
            w.Pill.gameObject.SetActive(false);
            return w;
        }

        void AnimateParts()
        {
            foreach (var w in parts)
            {
                if (w.Root == null || !w.Root.gameObject.activeSelf) continue;
                float k = w.Active ? 1f + 0.18f * (0.5f + 0.5f * Mathf.Sin(time * 6f)) : 0.8f;
                w.Ring.localScale = Vector3.one * k;
                if (w.Arrow.gameObject.activeSelf)
                {
                    // Slides out along the drag direction and back, like a "pull here" cue.
                    float t = Mathf.Repeat(time * 0.9f, 1f);
                    Vector2 dir = w.ArrowDir.normalized;
                    w.Arrow.anchoredPosition = dir * (90f + 110f * t);
                    var img = w.Arrow.GetComponent<Image>();
                    img.color = HudPalette.WithAlpha(HudPalette.Warn, 1f - 0.7f * t);
                }
            }
        }

#if UNITY_EDITOR
        /// <summary>Set by the editor snapshots, which draw the HUD on a picture of another size than the editor window.</summary>
        public static bool AnySizeForPreview;
#endif

        static bool OnScreen(Vector2 p)
        {
#if UNITY_EDITOR
            if (AnySizeForPreview) return true;
#endif
            return p.x > -10f && p.y > -10f && p.x < Screen.width + 10f && p.y < Screen.height + 10f;
        }

        // ---------- Action buttons ----------

        /// <summary>
        /// One round primary button bottom-right (in reach of the right thumb) and up to two secondary buttons bottom-left.
        /// Rebuilt only when <paramref name="key"/> changes. Pass HudButton.None for an empty slot.
        /// </summary>
        public void SetActions(HudButton primary, HudButton secondaryA, HudButton secondaryB, string key)
        {
            if (actionRoot == null || key == actionKey) return;
            actionKey = key;
            for (int i = actionRoot.childCount - 1; i >= 0; i--)
            {
                var child = actionRoot.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
            taps.RemoveAll(t => t.Rect == null || !t.Rect.gameObject.activeInHierarchy);
            holds.Clear();

            if (!primary.IsEmpty) BuildPrimary(primary);
            int slot = 0;
            if (!secondaryA.IsEmpty) BuildSecondary(secondaryA, slot++);
            if (!secondaryB.IsEmpty) BuildSecondary(secondaryB, slot);
        }

        void BuildPrimary(HudButton b)
        {
            var rt = NewRect(actionRoot, "Primary_" + b.Id);
            Place(rt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-Margin, Margin + 20f), new Vector2(PrimarySize, PrimarySize), new Vector2(1f, 0f));

            var track = NewRect(rt, "Track");
            Stretch(track);
            AddImage(track, b.Hold ? HudPalette.WithAlpha(Color.white, 0.28f) : HudPalette.WithAlpha(Color.black, 0.35f), HudSprites.Ring);

            var ringRt = NewRect(rt, "Ring");
            Stretch(ringRt);
            var ring = AddImage(ringRt, HudPalette.Text, HudSprites.Ring);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 0f;

            var face = NewRect(rt, "Face");
            Stretch(face);
            face.offsetMin = new Vector2(20f, 20f);
            face.offsetMax = new Vector2(-20f, -20f);
            AddImage(face, HudPalette.For(b.Tone), HudSprites.Circle);

            float textTop = 0f;
            if (b.Icon != null)
            {
                var icon = NewRect(face, "Icon");
                Place(icon, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(72f, 72f), new Vector2(0.5f, 1f));
                AddImage(icon, HudPalette.TextOn(b.Tone), b.Icon);
                textTop = 100f;
            }
            var text = NewText(face, b.Text, MinFont, HudPalette.TextOn(b.Tone), TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.offsetMin = new Vector2(16f, 16f);
            text.rectTransform.offsetMax = new Vector2(-16f, -(16f + textTop));
            FitText(text, 24, 34);
            if (b.Tone != HudTone.Warn) AddShadow(text);

            if (b.Hold) holds.Add(new HoldTarget { Id = b.Id, Rect = rt, Ring = ring });
            else AddTap(rt, b.OnTap);
        }

        void BuildSecondary(HudButton b, int slot)
        {
            var rt = NewRect(actionRoot, "Secondary_" + b.Id);
            float maxWidth = Mathf.Min(SecondaryMaxWidth, 1080f - 3f * Margin - PrimarySize);
            Place(rt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(Margin, Margin + 20f + slot * (SecondaryHeight + 16f)), new Vector2(maxWidth, SecondaryHeight), new Vector2(0f, 0f));
            var bg = AddImage(rt, HudPalette.For(b.Tone), HudSprites.Rounded);
            bg.type = Image.Type.Sliced;

            var clip = NewRect(rt, "Clip");
            Stretch(clip);
            clip.gameObject.AddComponent<RectMask2D>();
            var bar = NewRect(clip, "HoldFill");
            Stretch(bar);
            bar.anchorMax = new Vector2(0f, 1f);
            AddImage(bar, new Color(1f, 1f, 1f, 0.28f), null);

            float left = 30f;
            if (b.Icon != null)
            {
                var icon = NewRect(rt, "Icon");
                Place(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(56f, 56f), new Vector2(0f, 0.5f));
                AddImage(icon, HudPalette.TextOn(b.Tone), b.Icon);
                left = 96f;
            }
            var text = NewText(rt, b.Text, 34, HudPalette.TextOn(b.Tone), TextAnchor.MiddleLeft, FontStyle.Bold);
            text.rectTransform.offsetMin = new Vector2(left, 6f);
            text.rectTransform.offsetMax = new Vector2(-24f, -6f);
            FitText(text, 28, 34);
            if (b.Tone != HudTone.Warn) AddShadow(text);
            // As wide as its text (one line at 34 px), between the min and max width: short labels make short buttons.
            float textWidth = TextWidth(text, b.Text, 34);
            rt.sizeDelta = new Vector2(Mathf.Clamp(left + textWidth + 30f, SecondaryMinWidth, maxWidth), SecondaryHeight);

            if (b.Hold) holds.Add(new HoldTarget { Id = b.Id, Rect = rt, Bar = bar });
            else AddTap(rt, b.OnTap);
        }

        /// <summary>Progress of the hold button <paramref name="heldId"/> (others reset to 0).</summary>
        public void SetHoldProgress(string heldId, float progress01)
        {
            foreach (var h in holds)
            {
                float p = h.Id == heldId ? Mathf.Clamp01(progress01) : 0f;
                if (h.Ring != null) h.Ring.fillAmount = p;
                if (h.Bar != null) h.Bar.anchorMax = new Vector2(p, 1f);
                if (h.Rect != null) h.Rect.localScale = Vector3.one * (h.Id == heldId ? 0.96f : 1f);
            }
        }

        // ---------- Input ----------

        /// <summary>Id of the hold button under the finger, or null (always null while the keypad or result card is open).</summary>
        public string HeldActionId(Vector2 screenPoint)
        {
            if (keypad != null || resultCard != null) return null;
            foreach (var h in holds)
            {
                if (h.Rect == null || !h.Rect.gameObject.activeInHierarchy) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(h.Rect, screenPoint, null)) return h.Id;
            }
            return null;
        }

        /// <summary>Runs the tap button under the point. Returns true when the point is on the HUD's controls (not a world tap).</summary>
        public bool HandleTap(Vector2 screenPoint)
        {
            Layer layer = ModalLayer;
            for (int i = taps.Count - 1; i >= 0; i--)
            {
                var t = taps[i];
                if (t.Rect == null)
                {
                    taps.RemoveAt(i);
                    continue;
                }
                if (t.Layer != layer) continue;
                if (!t.Rect.gameObject.activeInHierarchy) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(t.Rect, screenPoint, null))
                {
                    t.Action?.Invoke();
                    Tapped?.Invoke();
                    return true;
                }
            }
            return layer != Layer.Hud || HeldActionId(screenPoint) != null;
        }

        /// <summary>True when a touch at this point belongs to the HUD, not the AR scene.</summary>
        public bool IsOverUi(Vector2 screenPoint)
        {
            if (keypad != null || resultCard != null) return true;
            foreach (var t in taps)
            {
                if (t.Layer == Layer.Hud && t.Rect != null && t.Rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(t.Rect, screenPoint, null)) return true;
            }
            return HeldActionId(screenPoint) != null;
        }

        // ---------- Keypad ----------

        /// <summary>Phone keypad like the real call screen: big number, round digits, green call button, delete, close.</summary>
        public void ShowKeypad(Action<string> dial, Action onClose)
        {
            if (keypad != null) return;
            onDial = dial;
            keypadBuffer = string.Empty;
            var root = NewRect(safeRoot, "Keypad");
            Stretch(root);
            keypad = root.gameObject;
            // The drill HUD would show through the dim background (hint and meters overlap the number): hide it meanwhile.
            if (hud != null) hud.gameObject.SetActive(false);
            AddImage(root, new Color(0f, 0f, 0f, 0.86f), null);

            var displayBox = NewRect(root, "DisplayBox");
            Place(displayBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(840f, 148f), new Vector2(0.5f, 1f));
            var dispBg = AddImage(displayBox, HudPalette.WithAlpha(HudPalette.PanelStrong, 0.9f), HudSprites.Rounded);
            dispBg.type = Image.Type.Sliced;
            keypadDisplay = NewText(displayBox, VNBlockedExit.KeypadEmpty, 68, HudPalette.TextDim, TextAnchor.MiddleCenter, FontStyle.Bold);
            var hint = NewText(root, "Gọi Cảnh sát PCCC và CNCH (114)", MinFont, HudPalette.Warn, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -346f), new Vector2(900f, 60f), new Vector2(0.5f, 1f));

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "*", "0", "#" };
            const float size = 190f, gapX = 60f, gapY = 34f;
            float gridTop = -460f;
            for (int i = 0; i < keys.Length; i++)
            {
                int col = i % 3, row = i / 3;
                string k = keys[i];
                var key = NewRect(root, "Key" + k);
                Place(key, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((col - 1) * (size + gapX), gridTop - row * (size + gapY)), new Vector2(size, size), new Vector2(0.5f, 1f));
                AddImage(key, new Color(1f, 1f, 1f, 0.18f), HudSprites.Circle);
                var kt = NewText(key, k, 76, HudPalette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                AddShadow(kt);
                AddTap(key, () => TypeKey(k), Layer.Keypad);
            }

            float bottomRowY = gridTop - 4f * (size + gapY);
            var call = NewRect(root, "Call");
            Place(call, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, bottomRowY), new Vector2(size, size), new Vector2(0.5f, 1f));
            AddImage(call, HudPalette.Safe, HudSprites.Circle);
            var callTxt = NewText(call, "Gọi", 46, HudPalette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            AddShadow(callTxt);
            AddTap(call, () =>
            {
                string n = keypadBuffer;
                var cb = onDial;
                HideKeypad();
                cb?.Invoke(n);
            }, Layer.Keypad);

            var del = NewRect(root, "Delete");
            Place(del, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(size + gapX, bottomRowY), new Vector2(size, size), new Vector2(0.5f, 1f));
            AddImage(del, HudPalette.WithAlpha(HudPalette.Neutral, 0.55f), HudSprites.Circle);
            NewText(del, "Xóa", 40, HudPalette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            AddTap(del, () =>
            {
                if (keypadBuffer.Length > 0) keypadBuffer = keypadBuffer.Substring(0, keypadBuffer.Length - 1);
                RefreshKeypadText();
            }, Layer.Keypad);

            var close = NewRect(root, "Close");
            Place(close, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-(size + gapX), bottomRowY), new Vector2(size, size), new Vector2(0.5f, 1f));
            AddImage(close, HudPalette.WithAlpha(HudPalette.Neutral, 0.45f), HudSprites.Circle);
            NewText(close, "Đóng", 40, HudPalette.TextDim, TextAnchor.MiddleCenter, FontStyle.Bold);
            AddTap(close, () =>
            {
                HideKeypad();
                onClose?.Invoke();
            }, Layer.Keypad);
        }

        void TypeKey(string k)
        {
            if (keypadBuffer.Length >= 12) return;
            keypadBuffer += k;
            RefreshKeypadText();
        }

        void RefreshKeypadText()
        {
            if (keypadDisplay == null) return;
            bool empty = keypadBuffer.Length == 0;
            keypadDisplay.text = empty ? VNBlockedExit.KeypadEmpty : keypadBuffer;
            keypadDisplay.fontSize = empty ? 68 : 96;
            keypadDisplay.color = empty ? HudPalette.TextDim : HudPalette.Text;
        }

        public void HideKeypad()
        {
            if (keypad != null) UnityEngine.Object.Destroy(keypad);
            keypad = null;
            if (hud != null) hud.gameObject.SetActive(true);
            keypadDisplay = null;
            taps.RemoveAll(t => t.Layer == Layer.Keypad);
        }

        // ---------- Result card ----------

        /// <summary>Score card: big score and stars, good actions with a green tick, mistakes with a red cross and one line why.</summary>
        public void ShowResult(HudResult r, Action onQuiz, Action onRetry, Action onHome)
        {
            HideResult();
            if (r == null) return;
            var root = NewRect(safeRoot, "Result");
            Stretch(root);
            resultCard = root.gameObject;
            if (hud != null) hud.gameObject.SetActive(false);
            AddImage(root, new Color(0f, 0f, 0f, 0.6f), null);

            var card = NewRect(root, "Card");
            card.anchorMin = new Vector2(0f, 0f);
            card.anchorMax = new Vector2(1f, 1f);
            card.offsetMin = new Vector2(Margin, Margin);
            card.offsetMax = new Vector2(-Margin, -Margin);
            var cardBg = AddImage(card, HudPalette.PanelStrong, HudSprites.Rounded);
            cardBg.type = Image.Type.Sliced;

            Color headColor = r.Passed ? HudPalette.Safe : HudPalette.Danger;
            var head = NewText(card, r.Title ?? string.Empty, 64, headColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(head.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 90f), new Vector2(0.5f, 1f));

            var score = NewText(card, Mathf.RoundToInt(r.Score).ToString(), 180, HudPalette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(600f, 200f), new Vector2(0.5f, 1f));
            var outOf = NewText(card, "/ 100 điểm   ·   " + (r.TimeText ?? string.Empty), MinFont, HudPalette.TextDim, TextAnchor.MiddleCenter, FontStyle.Normal);
            Place(outOf.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(900f, 50f), new Vector2(0.5f, 1f));

            for (int i = 0; i < 3; i++)
            {
                var s = NewRect(card, "Star" + i);
                Place(s, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2((i - 1) * 110f, -400f), new Vector2(96f, 96f), new Vector2(0.5f, 1f));
                AddImage(s, i < r.Stars ? HudPalette.Warn : HudPalette.WithAlpha(HudPalette.TextDim, 0.25f), HudSprites.Star);
            }

            float y = -520f;
            if (!string.IsNullOrEmpty(r.Subtitle))
            {
                var sub = NewText(card, r.Subtitle, 36, HudPalette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(900f, 90f), new Vector2(0.5f, 1f));
                y -= 100f;
            }

            // Lines: mistakes first (they are what the learner needs, and must never be the ones cut off), then ticks; each up to two lines of text in a subtle rounded row.
            var ordered = new List<ActionLine>();
            foreach (var l in r.Lines) if (!l.Good) ordered.Add(l);
            foreach (var l in r.Lines) if (l.Good) ordered.Add(l);
            // The room the phone really has, above the extra line and the buttons; rows get lower when there are many.
            const float lineGap = 10f;
            float cardHeight = (safeRoot.rect.height > 100f ? safeRoot.rect.height : 1920f) - 2f * Margin;
            float room = cardHeight + y - 240f;
            float lineH = Mathf.Clamp(room / Mathf.Max(1, ordered.Count) - lineGap, 66f, 88f);
            int maxLines = Mathf.Max(0, Mathf.FloorToInt((room + 1f) / (lineH + lineGap)));
            for (int i = 0; i < ordered.Count && i < maxLines; i++)
            {
                var l = ordered[i];
                var row = NewRect(card, "Line");
                Place(row, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, y), new Vector2(-64f, lineH), new Vector2(0.5f, 1f));
                var rowBg = AddImage(row, HudPalette.WithAlpha(l.Good ? HudPalette.Safe : HudPalette.Danger, 0.14f), HudSprites.Rounded);
                rowBg.type = Image.Type.Sliced;
                rowBg.pixelsPerUnitMultiplier = 2f;
                var icon = NewRect(row, "Icon");
                Place(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(46f, 46f), new Vector2(0f, 0.5f));
                AddImage(icon, l.Good ? HudPalette.Safe : HudPalette.Danger, l.Good ? HudSprites.Check : HudSprites.Cross);
                var t = NewText(row, l.Text, MinFont, HudPalette.Text, TextAnchor.MiddleLeft, FontStyle.Normal);
                t.rectTransform.offsetMin = new Vector2(78f, 4f);
                t.rectTransform.offsetMax = new Vector2(-18f, -4f);
                FitText(t, 26, MinFont);
                y -= (lineH + lineGap);
            }

            if (!string.IsNullOrEmpty(r.Extra))
            {
                var extra = NewText(card, r.Extra, MinFont, HudPalette.TextDim, TextAnchor.MiddleCenter, FontStyle.Italic);
                Place(extra.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y - 10f), new Vector2(900f, 60f), new Vector2(0.5f, 1f));
            }

            // Buttons along the bottom: Quiz (primary, blue), Retry, Home.
            float bw = (1080f - 2f * Margin - 4f * 24f) / 3f;
            ResultButton(card, "Làm quiz", HudTone.Info, 0, bw, onQuiz);
            ResultButton(card, "Thử lại", HudTone.Neutral, 1, bw, onRetry);
            ResultButton(card, "Trang chủ", HudTone.Neutral, 2, bw, onHome);
        }

        void ResultButton(RectTransform card, string text, HudTone tone, int index, float width, Action onTap)
        {
            var rt = NewRect(card, "Btn_" + text);
            Place(rt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f + index * (width + 24f), 30f), new Vector2(width, SecondaryHeight), new Vector2(0f, 0f));
            var bg = AddImage(rt, HudPalette.For(tone), HudSprites.Rounded);
            bg.type = Image.Type.Sliced;
            NewText(rt, text, 38, HudPalette.TextOn(tone), TextAnchor.MiddleCenter, FontStyle.Bold);
            AddTap(rt, () =>
            {
                HideResult();
                onTap?.Invoke();
            }, Layer.Result);
        }

        public void HideResult()
        {
            if (resultCard != null) UnityEngine.Object.Destroy(resultCard);
            resultCard = null;
            taps.RemoveAll(t => t.Layer == Layer.Result);
        }

        // ---------- Helpers ----------

        void AddTap(RectTransform rt, Action action, Layer layer = Layer.Hud)
        {
            taps.Add(new TapTarget { Rect = rt, Action = action, Layer = layer });
        }

        Text NewText(RectTransform parent, string text, int size, Color color, TextAnchor anchor, FontStyle style)
        {
            var rt = NewRect(parent, "Text");
            Stretch(rt);
            var t = rt.gameObject.AddComponent<Text>();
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
            return t;
        }

        /// <summary>A one-line label on a dark rounded pill below a widget, readable on bright and dark camera images.</summary>
        Text PillLabel(RectTransform parent, Vector2 offset, int size, out RectTransform pill)
        {
            pill = NewRect(parent, "LabelPill");
            Place(pill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), offset, new Vector2(200f, size + 26f), new Vector2(0.5f, 1f));
            var bg = AddImage(pill, HudPalette.WithAlpha(HudPalette.PanelStrong, 0.8f), HudSprites.Rounded);
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 1.6f;
            var t = NewText(pill, string.Empty, size, HudPalette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            pill.gameObject.SetActive(false);
            return t;
        }

        static void SetPillText(Text t, RectTransform pill, string text)
        {
            t.text = text;
            bool show = !string.IsNullOrEmpty(text);
            if (pill.gameObject.activeSelf != show) pill.gameObject.SetActive(show);
            if (show) pill.sizeDelta = new Vector2(Mathf.Min(1000f, t.preferredWidth + 44f), pill.sizeDelta.y);
        }

        /// <summary>Width of the longest line of <paramref name="s"/> at <paramref name="size"/> px in this text's font.</summary>
        static float TextWidth(Text t, string s, int size)
        {
            if (t.font == null || string.IsNullOrEmpty(s)) return 0f;
            var settings = t.GetGenerationSettings(new Vector2(4000f, 400f));
            settings.fontSize = size;
            settings.resizeTextForBestFit = false;
            settings.scaleFactor = 1f;
            float w = 0f;
            foreach (var line in s.Split('\n')) w = Mathf.Max(w, t.cachedTextGeneratorForLayout.GetPreferredWidth(line, settings));
            return w;
        }

        /// <summary>Best fit between min and max size; vertical truncate is needed for Unity to shrink the text.</summary>
        static void FitText(Text t, int min, int max)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = max;
            t.fontSize = max;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        static void AddShadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.8f);
            s.effectDistance = new Vector2(2f, -2f);
        }

        static Image AddImage(RectTransform rt, Color color, Sprite sprite)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Anchors a fixed-size rect at one anchor point.</summary>
        static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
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
