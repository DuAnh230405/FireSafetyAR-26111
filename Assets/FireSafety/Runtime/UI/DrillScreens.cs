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
            var col = NewScreen(Dark, 60f, 28f);
            Spacer(col, 1f);
            Label(col, VN.AppTitle, 74, Color.white, 220f, FontStyle.Bold);
            Label(col, VN.AppSubtitle, 40, Amber, 60f, FontStyle.Normal);
            Spacer(col, 0.6f);
            Button(col, VN.StartButton, Red, 170f, onStart);
            Label(col, VN.AreaNote, 34, new Color(0.85f, 0.88f, 0.92f), 110f, FontStyle.Normal);
            Spacer(col, 1f);
            Label(col, VN.SafetyNote, 28, new Color(0.7f, 0.72f, 0.76f), 150f, FontStyle.Italic);
        }

        public void ShowScenarioMenu(ScenarioDefinition[] scenarios, Action<ScenarioDefinition> onPick, Action onBack)
        {
            var col = NewScreen(Dark, 60f, 30f);
            Label(col, VN.ScenarioMenuTitle, 60, Color.white, 120f, FontStyle.Bold);
            foreach (var s in scenarios)
            {
                if (s == null) continue;
                var picked = s;
                if (s.enabled)
                {
                    Button(col, s.title, Green, 160f, () => onPick(picked));
                    Label(col, s.description, 32, new Color(0.85f, 0.88f, 0.92f), 150f, FontStyle.Normal);
                }
                else
                {
                    Button(col, s.title + "\n" + VN.ComingSoon, Grey, 160f, null);
                    Label(col, s.description, 30, new Color(0.6f, 0.62f, 0.66f), 80f, FontStyle.Italic);
                }
            }
            Spacer(col, 1f);
            Button(col, VN.BackButton, Grey, 120f, onBack);
        }

        /// <summary>Top card with a title, body and an error line, over the live camera.</summary>
        public void ShowInstruction(string title, string body, Action onQuit)
        {
            var col = NewScreen(new Color(0f, 0f, 0f, 0f), 32f, 14f);
            var card = NewCard(col, 420f);
            Label(card, title, 42, Color.white, 66f, FontStyle.Bold);
            instructionBody = Label(card, body, 32, new Color(0.9f, 0.92f, 0.95f), 190f, FontStyle.Normal);
            instructionError = Label(card, string.Empty, 30, Amber, 80f, FontStyle.Bold);
            Spacer(col, 1f);
            if (onQuit != null) Button(col, VN.QuitButton, Grey, 92f, onQuit);
        }

        public void SetInstruction(string body, string error)
        {
            if (instructionBody != null && body != null) instructionBody.text = body;
            if (instructionError != null) instructionError.text = error ?? string.Empty;
        }

        public void ShowBigMessage(string text)
        {
            var col = NewScreen(new Color(0f, 0f, 0f, 0.35f), 40f, 0f);
            Spacer(col, 1f);
            bigLabel = Label(col, text, 120, Color.white, 420f, FontStyle.Bold);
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

            var top = NewCard(col, 250f);
            var row = NewRect(top, "TopRow");
            var rowLayout = row.gameObject.AddComponent<LayoutElement>();
            rowLayout.preferredHeight = 110f;
            hudTimer = AbsoluteText(row, "00:00", 64, Color.white, new Vector2(0f, 0f), new Vector2(0.6f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
            AbsoluteButton(row, VN.QuitButton, Red, new Vector2(0.62f, 0.05f), new Vector2(1f, 0.95f), onQuit);
            hudHint = Label(top, VN.HintStart, 38, Amber, 110f, FontStyle.Bold);

            // Air bar.
            var airRow = NewRect(col, "AirBar");
            airRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            var bg = NewImage(airRow, "Bg", new Color(0.1f, 0.1f, 0.12f, 0.85f));
            Stretch(bg.rectTransform);
            airFillImage = NewImage(airRow, "Fill", new Color(0.25f, 0.72f, 0.95f, 1f));
            airFill = airFillImage.rectTransform;
            airFill.anchorMin = new Vector2(0f, 0f);
            airFill.anchorMax = new Vector2(1f, 1f);
            airFill.offsetMin = Vector2.zero;
            airFill.offsetMax = Vector2.zero;
            AbsoluteText(airRow, VN.AirLabel, 34, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);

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

                var fill = NewImage(rt, "HoldFill", new Color(1f, 1f, 1f, 0.3f)).rectTransform;
                fill.SetAsFirstSibling();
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
            card.anchorMax = new Vector2(0.94f, 0.8f);
            card.offsetMin = Vector2.zero;
            card.offsetMax = Vector2.zero;
            var cardImg = card.gameObject.AddComponent<Image>();
            cardImg.color = Dark;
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

        /// <summary>Instruction card with extra buttons under it (the first one green when it can be pressed, the others grey).</summary>
        /// <summary>Window-marking screen: a two-way switch for the window row (corridor / car park), then Done, Undo and Quit.</summary>
        public void ShowMarkWindows(string title, string body, string note, Action onQuit, bool corridorSelected,
            string corridorText, string outsideText, Action pickCorridor, Action pickOutside,
            string doneText, Action onDone, string undoText, Action onUndo)
        {
            var col = NewScreen(new Color(0f, 0f, 0f, 0f), 32f, 14f);
            var card = NewCard(col, 430f);
            Label(card, title, 42, Color.white, 66f, FontStyle.Bold);
            instructionBody = Label(card, body, 30, new Color(0.9f, 0.92f, 0.95f), 180f, FontStyle.Normal);
            Label(card, note ?? string.Empty, 28, new Color(0.6f, 0.9f, 1f), 70f, FontStyle.Normal);
            instructionError = Label(card, string.Empty, 30, Amber, 70f, FontStyle.Bold);
            Spacer(col, 1f);
            var row = ButtonRow(col, 104f);
            Button(row, corridorText, corridorSelected ? new Color(0.85f, 0.5f, 0.08f, 1f) : Grey, 104f, pickCorridor);
            Button(row, outsideText, corridorSelected ? Grey : Blue, 104f, pickOutside);
            Button(col, doneText, onDone != null ? Green : Grey, 104f, onDone);
            var bottom = ButtonRow(col, 92f);
            Button(bottom, undoText, Grey, 92f, onUndo);
            if (onQuit != null) Button(bottom, VN.QuitButton, Grey, 92f, onQuit);
        }

        public void ShowInstructionWithButtons(string title, string body, string note, Action onQuit, params (string text, Action action)[] extra)
        {
            var col = NewScreen(new Color(0f, 0f, 0f, 0f), 32f, 14f);
            var card = NewCard(col, 440f);
            Label(card, title, 42, Color.white, 66f, FontStyle.Bold);
            instructionBody = Label(card, body, 31, new Color(0.9f, 0.92f, 0.95f), 190f, FontStyle.Normal);
            Label(card, note ?? string.Empty, 28, new Color(0.6f, 0.9f, 1f), 70f, FontStyle.Normal);
            instructionError = Label(card, string.Empty, 30, Amber, 70f, FontStyle.Bold);
            Spacer(col, 1f);
            // First extra button (the main one) full width; the rest share one row with Quit.
            // A lone extra button (Undo) is a minor action: it goes in the bottom row too.
            int first = extra.Length > 1 ? 1 : 0;
            if (first == 1) Button(col, extra[0].text, extra[0].action != null ? Green : Grey, 104f, extra[0].action);
            var bottom = ButtonRow(col, 92f);
            for (int i = first; i < extra.Length; i++) Button(bottom, extra[i].text, Grey, 92f, extra[i].action);
            if (onQuit != null) Button(bottom, VN.QuitButton, Grey, 92f, onQuit);
        }

        public void ShowResult(DrillResult r, Action onQuiz, Action onRetry, Action onHome)
        {
            var col = NewScreen(Dark, 50f, 10f);
            Label(col, r.Passed ? VN.PassTitle : VN.FailTitle, 96, r.Passed ? new Color(0.35f, 0.95f, 0.5f) : new Color(1f, 0.4f, 0.35f), 130f, FontStyle.Bold);
            if (!string.IsNullOrEmpty(r.Reason)) Label(col, r.Reason, 36, Amber, 60f, FontStyle.Bold);
            Label(col, Stars(r.Stars), 70, Amber, 90f, FontStyle.Normal);

            string stats =
                VN.ScoreLabel + ": " + Mathf.RoundToInt(r.Score) + "/100     " + VN.TimeLabel + ": " + DrillRules.FormatClock(Mathf.FloorToInt(r.Seconds)) + "\n" +
                VN.HazardLabel + ": " + r.HazardContacts + "     " + VN.WrongLabel + ": " + r.WrongActions + "\n" +
                VN.MinAirLabel + ": " + Mathf.RoundToInt(r.MinAir * 100f) + "%     " + VN.FpsLabel + ": " + Mathf.RoundToInt(r.FpsAverage) + " / " + Mathf.RoundToInt(r.FpsMin);
            Label(col, stats, 32, Color.white, 160f, FontStyle.Normal);

            foreach (var a in r.Actions)
            {
                var t = Label(col, (a.Good ? "✓  " : "✗  ") + a.Text, 32, a.Good ? new Color(0.55f, 0.95f, 0.6f) : new Color(1f, 0.55f, 0.5f), 52f, FontStyle.Normal);
                t.alignment = TextAnchor.MiddleLeft;
            }

            Spacer(col, 1f);
            Button(col, VN.QuizButton, Blue, 120f, onQuiz);
            Button(col, VN.RetryButton, Red, 120f, onRetry);
            Button(col, VN.HomeButton, Grey, 110f, onHome);
        }

        public void ShowQuestion(int index, int total, string question, string[] options, Action<int> onPick)
        {
            var col = NewScreen(Dark, 60f, 24f);
            Label(col, string.Format(VN.QuizTitleFormat, index + 1, total), 44, Amber, 80f, FontStyle.Bold);
            Label(col, question, 42, Color.white, 260f, FontStyle.Bold);
            for (int i = 0; i < options.Length; i++)
            {
                int picked = i;
                var b = Button(col, options[i], Blue, 170f, () => onPick(picked));
                var txt = b.GetComponentInChildren<Text>();
                txt.fontSize = 34;
                txt.fontStyle = FontStyle.Normal;
            }
            Spacer(col, 1f);
        }

        public void ShowAnswer(bool correct, string correctOption, string explanation, bool isLast, Action onNext)
        {
            var col = NewScreen(Dark, 60f, 28f);
            Spacer(col, 0.5f);
            Label(col, correct ? VN.QuizCorrect : VN.QuizWrong, 80, correct ? new Color(0.35f, 0.95f, 0.5f) : new Color(1f, 0.45f, 0.4f), 130f, FontStyle.Bold);
            Label(col, VN.QuizAnswerPrefix + correctOption, 38, Color.white, 200f, FontStyle.Bold);
            if (!string.IsNullOrEmpty(explanation)) Label(col, explanation, 34, new Color(0.85f, 0.88f, 0.92f), 300f, FontStyle.Normal);
            Spacer(col, 1f);
            Button(col, isLast ? VN.FinishQuizButton : VN.NextButton, Blue, 140f, onNext);
        }

        public void ShowQuizSummary(int correct, int total, Action onRetry, Action onHome)
        {
            var col = NewScreen(Dark, 60f, 30f);
            Spacer(col, 1f);
            Label(col, VN.QuizSummaryTitle, 64, Color.white, 120f, FontStyle.Bold);
            Label(col, string.Format(VN.QuizSummaryFormat, correct, total), 48, Amber, 100f, FontStyle.Bold);
            Spacer(col, 1f);
            Button(col, VN.RetryButton, Red, 140f, onRetry);
            Button(col, VN.HomeButton, Grey, 130f, onHome);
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
        }

        // ---------- building blocks ----------

        static string Stars(int n)
        {
            return new string('★', n) + new string('☆', Mathf.Max(0, 3 - n));
        }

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
            img.color = Card;
            img.raycastTarget = false;
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(30, 30, 20, 20);
            layout.spacing = 6f;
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
            img.color = color;
            if (onClick == null) img.color = color * new Color(0.8f, 0.8f, 0.8f, 1f);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = Mathf.Max(88f, height);
            le.flexibleHeight = 0f;
            var label = AbsoluteText(rt, text, height < 110f ? 36 : 42, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);
            label.rectTransform.offsetMin = new Vector2(20f, 6f);
            label.rectTransform.offsetMax = new Vector2(-20f, -6f);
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
            img.color = color;
            buttons.Add(new TapButton { Rect = rt, Action = onClick });
            AbsoluteText(rt, text, 40, Color.white, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter, FontStyle.Bold);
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
