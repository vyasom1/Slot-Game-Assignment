using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SlotGame;
using SlotGame.Audio;
using SlotGame.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// One-command scene setup for the slot game. Imports the supplied assignment
    /// artwork (symbols, cabinet, background, panels and arrow buttons), wires the
    /// shared SlotGameConfig asset to it, then builds and saves
    /// Assets/Scenes/Main.unity with every reference connected. Re-running is safe:
    /// existing assets are reused and the scene is rebuilt identically.
    /// </summary>
    public static class MainSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        public const string ConfigPath = "Assets/Config/SlotGameConfig.asset";
        public const string ArtFolder = "Assets/Art/SlotMachine";
        public const string UiFolder = "Assets/UI";

        private const string CabinetPath = ArtFolder + "/slot-machine1.png";
        private const string BackgroundPath = UiFolder + "/bg_gradient.png";
        private const string PopupPath = UiFolder + "/popup.png";
        private const string MiddleBoxPath = UiFolder + "/slot_machine_Middle_box.png";
        private const string ArrowRightPath = UiFolder + "/slot_machine_buttons-03.png";
        private const string ArrowLeftPath = UiFolder + "/slot_machine_buttons-04.png";

        // Supplied symbol art: 1=7, 2=cherries, 3=bell, 4=BAR (all 96x96).
        private static readonly string[] SymbolPaths =
        {
            ArtFolder + "/slot-symbol1.png",
            ArtFolder + "/slot-symbol2.png",
            ArtFolder + "/slot-symbol3.png",
            ArtFolder + "/slot-symbol4.png"
        };

        // Supplied cabinet frames showing different lever positions (slot-machine1
        // is the idle cabinet; slot-machine2/3/4 are the pull-and-return frames).
        private const string CabinetIdlePath = ArtFolder + "/slot-machine1.png";
        private static readonly string[] LeverFramePaths =
        {
            ArtFolder + "/slot-machine2.png",
            ArtFolder + "/slot-machine3.png",
            ArtFolder + "/slot-machine4.png"
        };

        // Cabinet artwork metrics (measured from slot-machine1.png, 816x624).
        private const float CabinetWidth = 816f;
        private const float CabinetHeight = 624f;
        private const float WindowWidth = 108f;
        private const float WindowHeight = 180f;
        private const float WindowCenterY = -38.5f;   // relative to the cabinet centre
        private static readonly float[] WindowCenterX = { -125.5f, 4.5f, 134.5f };

        // Canvas layout (1280x720 reference, Unity coordinates with origin at centre).
        private static readonly Vector2 CabinetPosition = new Vector2(-208f, 0f);
        private const float RightColumnX = 430f;

        private static readonly Color Accent = Hex("#F5C542");
        private static readonly Color TextPrimary = Hex("#FFFFFF");
        private static readonly Color TextMuted = Hex("#C9CFE8");

        [MenuItem("Tools/Slot Game/Create Main Scene")]
        public static void CreateMainScene()
        {
            try
            {
                EnsureFolder("Assets/Art");
                EnsureFolder(ArtFolder);
                EnsureFolder(UiFolder);
                EnsureFolder("Assets/Config");
                EnsureFolder("Assets/Scenes");

                Sprite background = ConfigureSingleSprite(BackgroundPath, 2048);
                Sprite cabinet = ConfigureSingleSprite(CabinetPath, 1024);
                Sprite cabinetIdle = ConfigureSingleSprite(CabinetIdlePath, 1024);
                Sprite popup = ConfigureSingleSprite(PopupPath, 2048);
                Sprite middleBox = ConfigureSingleSprite(MiddleBoxPath, 1024);

                var symbolSprites = new Sprite[SymbolPaths.Length];
                for (int i = 0; i < SymbolPaths.Length; i++)
                    symbolSprites[i] = ConfigureSingleSprite(SymbolPaths[i], 256);

                Sprite[] leverSprites = new Sprite[LeverFramePaths.Length];
                for (int i = 0; i < LeverFramePaths.Length; i++)
                    leverSprites[i] = ConfigureSingleSprite(LeverFramePaths[i], 1024);

                Sprite[] leftArrow = ConfigureArrowSheet(ArrowLeftPath);
                Sprite[] rightArrow = ConfigureArrowSheet(ArrowRightPath);

                SlotGameConfig config = EnsureConfig();
                ConfigureConfig(config, symbolSprites);

                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null)
                    throw new InvalidOperationException("Built-in font LegacyRuntime.ttf is unavailable.");

                UnityEngine.SceneManagement.Scene active = EditorSceneManager.GetActiveScene();
                if (active.isDirty)
                    EditorSceneManager.SaveScene(active); // never discard an open scene's changes

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BuildHierarchy(config, font, background, cabinet, cabinetIdle, popup, middleBox, leverSprites, leftArrow, rightArrow);
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
                AddSceneToBuildSettings();

                AssetDatabase.SaveAssets();
                Debug.Log("[Slot Game] Created " + ScenePath + " from the supplied artwork using " + ConfigPath + ".");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        // ---------------------------------------------------------------- hierarchy

        private static void BuildHierarchy(SlotGameConfig config, Font font, Sprite background, Sprite cabinet,
            Sprite cabinetIdle, Sprite popup, Sprite middleBox, Sprite[] leverSprites, Sprite[] leftArrow,
            Sprite[] rightArrow)
        {
            Vector2 top = new Vector2(0.5f, 1f);
            Vector2 centre = new Vector2(0.5f, 0.5f);

            // Camera + light (standard scene setup).
            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            Camera camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex("#171130");
            camera.orthographic = true;
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);

            var lightGo = new GameObject("Directional Light", typeof(Light));
            Light light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // The project uses the Input System package only.
            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
            eventSystemGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            // Canvas: 1280x720 reference, scale with screen size.
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            Transform canvasT = canvasGo.transform;

            // Dedicated, DontDestroyOnLoad audio source host (no background music).
            var audioGo = new GameObject("AudioController", typeof(AudioController));
            audioGo.transform.SetParent(canvasT, false);
            AudioController audioController = audioGo.GetComponent<AudioController>();

            // Supplied background art (1920x1080, same 16:9 ratio as the canvas).
            RectTransform backgroundRect = CreateRect("Background", canvasT, Vector2.zero, Vector2.one, centre, Vector2.zero, Vector2.zero);
            Image backgroundImage = AddImage(backgroundRect, Color.white);
            backgroundImage.sprite = background;

            // Supplied cabinet art with the three reel viewports overlaid on its
            // baked reel windows (measured at x229/359/489, y261..440, 108x180).
            RectTransform cabinetRect = CreateRect("Cabinet", canvasT, centre, centre, centre, CabinetPosition, new Vector2(CabinetWidth, CabinetHeight));
            Image cabinetImage = AddImage(cabinetRect, Color.white);
            cabinetImage.sprite = cabinet;

            var reelViews = new ReelView[SpinResult.ReelCount];
            for (int i = 0; i < reelViews.Length; i++)
            {
                RectTransform viewport = CreateRect("Viewport_" + (i + 1), cabinetRect, centre, centre, centre,
                    new Vector2(WindowCenterX[i], WindowCenterY), new Vector2(WindowWidth, WindowHeight));
                viewport.gameObject.AddComponent<RectMask2D>();
                reelViews[i] = viewport.gameObject.AddComponent<ReelView>();
            }

            // Visible centre payline, drawn over the reel windows.
            RectTransform payline = CreateRect("Payline", cabinetRect, centre, centre, centre,
                new Vector2(4.5f, WindowCenterY), new Vector2(380f, 3f));
            Image paylineImage = AddImage(payline, Accent);
            paylineImage.color = new Color(Accent.r, Accent.g, Accent.b, 0.9f);

            // ---- Right column: status, readouts, spin, bet controls, paytable ----

            RectTransform status = CreateRect("StatusText", canvasT, centre, centre, centre,
                new Vector2(RightColumnX, 290f), new Vector2(392f, 50f));
            AddText(status, font, GameController.StatusPlaceYourBet, 30, TextPrimary, TextAnchor.MiddleCenter);

            Text creditsValue = CreateReadout(canvasT, font, "CREDITS", new Vector2(RightColumnX - 130f, 185f));
            Text betValue = CreateReadout(canvasT, font, "BET", new Vector2(RightColumnX, 185f));
            Text lastWinValue = CreateReadout(canvasT, font, "LAST WIN", new Vector2(RightColumnX + 130f, 185f));

            // Bet -/+ using the supplied left/right arrow sheets (4 states each).
            RectTransform minusRt = CreateRect("BetMinusButton", canvasT, centre, centre, centre,
                new Vector2(RightColumnX - 42f, 100f), new Vector2(56f, 56f));
            Button betMinus = CreateArrowButton(minusRt, leftArrow);
            RectTransform plusRt = CreateRect("BetPlusButton", canvasT, centre, centre, centre,
                new Vector2(RightColumnX + 42f, 100f), new Vector2(56f, 56f));
            Button betPlus = CreateArrowButton(plusRt, rightArrow);

            // Spin button built on the supplied gold-bordered panel.
            RectTransform spinRt = CreateRect("SpinButton", canvasT, centre, centre, centre,
                new Vector2(RightColumnX, -20f), new Vector2(300f, 126f));
            Button spinButton = CreateTextButton(spinRt, font, "SPIN", 44, middleBox, SpinColors(),
                Accent, TextPrimary, Hex("#9096A6"));

            // Compact paytable on the supplied popup panel, with internal padding
            // so the title and all four rows sit fully inside and clear of the edges.
            RectTransform paytablePanel = CreateRect("PaytablePanel", canvasT, centre, centre, centre,
                new Vector2(RightColumnX, -228f), new Vector2(392f, 224f));
            Image paytableImage = AddImage(paytablePanel, Color.white);
            paytableImage.sprite = popup;

            RectTransform paytableRt = CreateRect("Paytable", paytablePanel, centre, centre, centre,
                Vector2.zero, new Vector2(360f, 196f));
            PaytableView paytable = paytableRt.gameObject.AddComponent<PaytableView>();
            paytable.Configure(font, 18, TextPrimary, Accent);

            // Reset Demo under the cabinet, bottom-left.
            RectTransform resetRt = CreateRect("ResetButton", canvasT, centre, centre, centre,
                new Vector2(-541f, -336f), new Vector2(150f, 36f));
            Button resetButton = CreateTextButton(resetRt, font, "RESET DEMO", 15, null, ResetColors(),
                Hex("#E8EAF2"), TextPrimary, Hex("#767C8C"));

            // Controller wired to everything above.
            var controllerGo = new GameObject("GameController");
            GameController controller = controllerGo.AddComponent<GameController>();
            var controllerSo = new SerializedObject(controller);
            controllerSo.FindProperty("config").objectReferenceValue = config;
            SerializedProperty reelsProp = controllerSo.FindProperty("reels");
            reelsProp.arraySize = reelViews.Length;
            for (int i = 0; i < reelViews.Length; i++)
                reelsProp.GetArrayElementAtIndex(i).objectReferenceValue = reelViews[i];
            controllerSo.FindProperty("creditsValue").objectReferenceValue = creditsValue;
            controllerSo.FindProperty("betValue").objectReferenceValue = betValue;
            controllerSo.FindProperty("lastWinValue").objectReferenceValue = lastWinValue;
            controllerSo.FindProperty("statusText").objectReferenceValue = status.GetComponent<Text>();
            controllerSo.FindProperty("spinButton").objectReferenceValue = spinButton;
            controllerSo.FindProperty("betMinusButton").objectReferenceValue = betMinus;
            controllerSo.FindProperty("betPlusButton").objectReferenceValue = betPlus;
            controllerSo.FindProperty("resetButton").objectReferenceValue = resetButton;
            controllerSo.FindProperty("paytable").objectReferenceValue = paytable;
            controllerSo.FindProperty("statusColor").colorValue = TextPrimary;
            controllerSo.FindProperty("winColor").colorValue = Accent;
            controllerSo.FindProperty("cabinetImage").objectReferenceValue = cabinetImage;
            controllerSo.FindProperty("cabinetIdle").objectReferenceValue = cabinetIdle;

            SerializedProperty leverProp = controllerSo.FindProperty("leverFrames");
            leverProp.arraySize = leverSprites.Length;
            for (int i = 0; i < leverSprites.Length; i++)
                leverProp.GetArrayElementAtIndex(i).objectReferenceValue = leverSprites[i];

            controllerSo.FindProperty("audioController").objectReferenceValue = audioController;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire the requested spin music (silent if the clip is absent).
            var spinMusicClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/floraphonic-you-win-sequence-1-183948.mp3");
            if (spinMusicClip != null)
            {
                var audioSo = new SerializedObject(audioController);
                audioSo.FindProperty("spinMusic").objectReferenceValue = spinMusicClip;
                audioSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // SOUND ON/OFF toggle, top-right with safe margins (clear of SPIN,
            // paytable, status text and other controls).
            RectTransform soundRt = CreateRect("SoundButton", canvasT, centre, centre, centre,
                new Vector2(540f, 340f), new Vector2(110f, 32f));
            var soundButton = soundRt.gameObject.AddComponent<Button>();
            var soundImage = soundRt.gameObject.AddComponent<Image>();
            soundImage.color = new Color(0.16f, 0.14f, 0.24f);
            soundImage.raycastTarget = true;
            soundButton.targetGraphic = soundImage;
            soundButton.transition = Selectable.Transition.ColorTint;
            soundButton.colors = new ColorBlock
            {
                normalColor = new Color(0.16f, 0.14f, 0.24f),
                highlightedColor = new Color(0.26f, 0.24f, 0.34f),
                pressedColor = new Color(0.1f, 0.08f, 0.18f),
                selectedColor = new Color(0.26f, 0.24f, 0.34f),
                disabledColor = new Color(0.08f, 0.07f, 0.12f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
            RectTransform soundLabelRt = CreateRect("Label", soundRt, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var soundLabel = AddText(soundLabelRt, font, controller.SoundMuted ? "SOUND OFF" : "SOUND ON", 13,
                TextPrimary, TextAnchor.MiddleCenter);
            soundButton.onClick.AddListener(() =>
            {
                controller.ToggleSound();
                soundLabel.text = controller.SoundMuted ? "SOUND OFF" : "SOUND ON";
            });
        }

        private static Text CreateReadout(Transform parent, Font font, string labelText, Vector2 position)
        {
            Vector2 top = new Vector2(0.5f, 1f);
            Vector2 centre = new Vector2(0.5f, 0.5f);

            RectTransform group = CreateRect(labelText + "Group", parent, centre, centre, centre, position, new Vector2(130f, 70f));
            RectTransform label = CreateRect("Label", group, top, top, top, new Vector2(0f, -4f), new Vector2(130f, 18f));
            AddText(label, font, labelText, 15, TextMuted, TextAnchor.MiddleCenter);
            RectTransform value = CreateRect("Value", group, centre, centre, centre, new Vector2(0f, -12f), new Vector2(130f, 36f));
            return AddText(value, font, "0", 30, TextPrimary, TextAnchor.MiddleCenter);
        }

        // ------------------------------------------------------------------- assets

        private static SlotGameConfig EnsureConfig()
        {
            SlotGameConfig config = AssetDatabase.LoadAssetAtPath<SlotGameConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SlotGameConfig>();
                config.ApplyDefaults();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            return config;
        }

        /// <summary>Writes the playable economy and the four supplied symbols into the config asset.</summary>
        private static void ConfigureConfig(SlotGameConfig config, Sprite[] symbolSprites)
        {
            if (symbolSprites == null || symbolSprites.Length != 4)
                throw new InvalidOperationException("Expected the four supplied symbol sprites.");

            var so = new SerializedObject(config);
            so.FindProperty("startingCredits").intValue = 1000;

            SerializedProperty steps = so.FindProperty("betSteps");
            steps.arraySize = 3;
            steps.GetArrayElementAtIndex(0).intValue = 10;
            steps.GetArrayElementAtIndex(1).intValue = 50;
            steps.GetArrayElementAtIndex(2).intValue = 100;

            // Weight = relative draw chance, multiplier = credits won per credit bet.
            SerializedProperty symbols = so.FindProperty("symbols");
            symbols.ClearArray();
            AddSymbol(symbols, "SEVEN", "SEVEN", 2, 50, symbolSprites[0]);
            AddSymbol(symbols, "CHERRY", "CHERRY", 15, 6, symbolSprites[1]);
            AddSymbol(symbols, "BELL", "BELL", 8, 12, symbolSprites[2]);
            AddSymbol(symbols, "BAR", "BAR", 5, 20, symbolSprites[3]);
            so.ApplyModifiedPropertiesWithoutUndo();

            config.Validate(); // fail loudly if the asset cannot drive a spin
        }

        private static void AddSymbol(SerializedProperty array, string id, string displayName, int weight, int multiplier, Sprite sprite)
        {
            int index = array.arraySize;
            array.arraySize = index + 1;
            SerializedProperty element = array.GetArrayElementAtIndex(index);
            element.FindPropertyRelative("id").stringValue = id;
            element.FindPropertyRelative("displayName").stringValue = displayName;
            element.FindPropertyRelative("reelWeight").intValue = weight;
            element.FindPropertyRelative("payoutMultiplier").intValue = multiplier;
            element.FindPropertyRelative("sprite").objectReferenceValue = sprite;
        }

        private static Sprite ConfigureSingleSprite(string path, int maxSize)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("Missing supplied artwork: " + path);

            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = maxSize;
                importer.spritePixelsPerUnit = 100;
                importer.SaveAndReimport();
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                throw new InvalidOperationException("Could not load sprite: " + path);
            return sprite;
        }

        /// <summary>
        /// Imports a supplied 256x1024 button sheet as four sliced states:
        /// Normal (top), Highlighted, Pressed, Disabled (bottom).
        /// </summary>
        private static Sprite[] ConfigureArrowSheet(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException("Missing supplied artwork: " + path);

            SpriteMetaData[] existingSheet = importer.spritesheet;
            bool needsImport = importer.textureType != TextureImporterType.Sprite
                || importer.spriteImportMode != SpriteImportMode.Multiple
                || existingSheet == null
                || existingSheet.Length != 4;

            if (needsImport)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 1024;
                importer.spritePixelsPerUnit = 100;

                string[] names = { "Normal", "Highlighted", "Pressed", "Disabled" };
                var entries = new SpriteMetaData[4];
                for (int i = 0; i < 4; i++)
                {
                    var data = new SpriteMetaData();
                    data.name = names[i];
                    // Rows are stacked top-to-bottom in the sheet; Unity rects measure y from the bottom.
                    data.rect = new Rect(0f, 768f - (i * 256f), 256f, 256f);
                    data.alignment = (int)SpriteAlignment.Center;
                    data.pivot = new Vector2(0.5f, 0.5f);
                    entries[i] = data;
                }

                importer.spritesheet = entries;
                importer.SaveAndReimport();
            }

            var byName = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (UnityEngine.Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                var sprite = obj as Sprite;
                if (sprite != null)
                    byName[sprite.name] = sprite;
            }

            Sprite normal;
            Sprite highlighted;
            Sprite pressed;
            Sprite disabled;
            if (!byName.TryGetValue("Normal", out normal) ||
                !byName.TryGetValue("Highlighted", out highlighted) ||
                !byName.TryGetValue("Pressed", out pressed) ||
                !byName.TryGetValue("Disabled", out disabled))
            {
                throw new InvalidOperationException("Could not load the four button states from " + path);
            }

            return new[] { normal, highlighted, pressed, disabled };
        }

        private static void AddSceneToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ------------------------------------------------------------------ helpers

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            if (parent != null)
                rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image AddImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text AddText(RectTransform rect, Font font, string content, int fontSize, Color color, TextAnchor alignment)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Icon button driven by the supplied four-state arrow sheet (SpriteSwap transition).</summary>
        private static Button CreateArrowButton(RectTransform rect, Sprite[] states)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = states[0];
            image.color = Color.white;
            image.raycastTarget = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = states[1],
                pressedSprite = states[2],
                selectedSprite = states[1],
                disabledSprite = states[3]
            };
            return button;
        }

        /// <summary>Labelled button; background sprite may be null for a flat button.</summary>
        private static Button CreateTextButton(RectTransform rect, Font font, string label, int fontSize,
            Sprite background, ColorBlock colors, Color textColor, Color hoverTextColor, Color disabledTextColor)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = background;
            image.color = colors.normalColor;
            image.raycastTarget = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = colors;

            RectTransform labelRect = CreateRect("Label", rect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Text labelText = AddText(labelRect, font, label, fontSize, textColor, TextAnchor.MiddleCenter);

            var tint = rect.gameObject.AddComponent<UiButtonLabel>();
            tint.Configure(labelText, textColor, hoverTextColor, disabledTextColor);
            return button;
        }

        private static ColorBlock SpinColors()
        {
            return new ColorBlock
            {
                normalColor = new Color(0.94f, 0.95f, 0.98f, 1f),
                highlightedColor = Color.white,
                pressedColor = new Color(0.8f, 0.81f, 0.86f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.5f, 0.5f, 0.58f, 1f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
        }

        private static ColorBlock ResetColors()
        {
            return new ColorBlock
            {
                normalColor = Hex("#2B2E3D"),
                highlightedColor = Hex("#3F445A"),
                pressedColor = Hex("#1F2230"),
                selectedColor = Hex("#3F445A"),
                disabledColor = Hex("#242634"),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
        }

        private static Color Hex(string html)
        {
            Color color;
            return ColorUtility.TryParseHtmlString(html, out color) ? color : Color.magenta;
        }
    }
}
