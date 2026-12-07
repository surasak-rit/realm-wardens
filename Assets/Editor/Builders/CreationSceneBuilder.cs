using RealmWardens.Character;
using RealmWardens.Creation;
using RealmWardens.Data;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace RealmWardens.EditorTools
{
    /// <summary>
    /// Builds the CharacterCreation scene (GDD 3.1): 3D preview turntable + portrait UI with
    /// Race / Class / Appearance / Name / Confirm views. Re-running overwrites the scene.
    /// </summary>
    public static class CreationSceneBuilder
    {
        public const string ScenePath = ProjectSetup.Root + "/Scenes/CharacterCreation.unity";

        private static readonly Color PanelColor = new Color(0.08f, 0.1f, 0.16f, 0.88f);
        private static readonly Color ButtonColor = new Color(0.22f, 0.25f, 0.33f);
        private static readonly Color AccentColor = new Color(0.98f, 0.73f, 0.2f);
        private static readonly Color TextColor = new Color(0.96f, 0.96f, 0.98f);
        private static readonly Color Background = new Color(0.36f, 0.52f, 0.68f);

        private static TMP_FontAsset s_font;

        [MenuItem("Tools/RealmWardens/Setup/4. Build Character Creation Scene", priority = 14)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (Build()) SceneBuilder.SyncBuildSettings();
        }

        /// <summary>Returns false (and explains why) if TextMeshPro essentials are not imported yet.</summary>
        public static bool Build()
        {
            if (!EnsureTmpEssentials()) return false;
            ProjectSetup.EnsureFolders();

            if (AssetDatabase.LoadAssetAtPath<CharacterDatabase>(CharacterDataBuilder.DatabasePath) == null)
                CharacterDataBuilder.Build(false);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Load after NewScene: opening a scene unloads unused assets, so a reference held from before
            // becomes a destroyed object and is saved as an empty _database (fileID 0).
            var db = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(CharacterDataBuilder.DatabasePath);
            var stage = BuildStage(db);
            var controller = BuildUi(db, stage);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeObject = controller;
            Debug.Log($"[Setup] Character creation scene built: {ScenePath}");
            return true;
        }

        private static bool EnsureTmpEssentials()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null && TMP_Settings.defaultFontAsset != null)
            {
                s_font = TMP_Settings.defaultFontAsset;
                return true;
            }
            EditorUtility.DisplayDialog("TextMeshPro needed",
                "Import TextMeshPro essentials first:\nWindow → TextMeshPro → Import TMP Essential Resources\n\n" +
                "Then run Tools → RealmWardens → Setup → 4. Build Character Creation Scene again.", "OK");
            Debug.LogWarning("[Setup] Character creation scene skipped: TMP Essential Resources are not imported.");
            return false;
        }

        // ───────────────────────── 3D preview ─────────────────────────

        private static PreviewStage BuildStage(CharacterDatabase db)
        {
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.96f, 0.9f);
            lightGo.transform.rotation = Quaternion.Euler(40f, 150f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.65f, 0.68f, 0.75f);
            RenderSettings.skybox = null;

            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            pedestal.transform.position = new Vector3(0f, -0.05f, 0f);
            pedestal.transform.localScale = new Vector3(2.2f, 0.05f, 2.2f);
            Object.DestroyImmediate(pedestal.GetComponent<Collider>());
            pedestal.GetComponent<Renderer>().sharedMaterial = SceneBuilder.GetOrCreateMaterial("M_Pedestal", new Color(0.42f, 0.62f, 0.33f));

            var root = new GameObject("PreviewStage");
            var turntable = new GameObject("Turntable").transform;
            turntable.SetParent(root.transform, false);
            var character = new GameObject("Character");
            character.transform.SetParent(turntable, false);
            var appearance = character.AddComponent<CharacterAppearance>();
            appearance.PlaceholderMaterial = db.PlaceholderMaterial;
            var motion = character.AddComponent<PlaceholderRigAnimator>();

            var stage = root.AddComponent<PreviewStage>();
            Wire(stage, "_appearance", appearance);
            Wire(stage, "_motion", motion);
            Wire(stage, "_turntable", turntable);

            // Lens shift puts the character in the upper half, above the UI panel.
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;
            cam.usePhysicalProperties = true;
            cam.fieldOfView = 30f;
            cam.lensShift = new Vector2(0f, -0.24f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.transform.SetPositionAndRotation(new Vector3(0f, 1.25f, 6.2f), Quaternion.Euler(4f, 180f, 0f));
            return stage;
        }

        // ───────────────────────── UI ─────────────────────────

        private static CharacterCreationController BuildUi(CharacterDatabase db, PreviewStage stage)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if RW_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif

            var canvasRt = CreateCanvas("Canvas");

            // Drag area over the preview
            var drag = Node("PreviewDragArea", canvasRt);
            Stretch(drag, 0f, 0.5f, 1f, 0.9f);
            drag.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var dragArea = drag.gameObject.AddComponent<PreviewDragArea>();
            Wire(dragArea, "_stage", stage);

            // Header
            var header = Node("Header", canvasRt);
            Stretch(header, 0f, 0.9f, 1f, 1f);
            var title = Text(header, "StepTitle", "Choose your Race", 54, TextAlignmentOptions.Center);
            Stretch(title.rectTransform, 0f, 0.3f, 1f, 1f);
            title.fontStyle = FontStyles.Bold;
            var counter = Text(header, "StepCounter", "1 / 5", 28, TextAlignmentOptions.Center);
            Stretch(counter.rectTransform, 0f, 0f, 1f, 0.35f);

            // Content panel
            var panel = Node("Panel", canvasRt);
            Stretch(panel, 0.04f, 0.09f, 0.96f, 0.5f);
            panel.gameObject.AddComponent<Image>().color = PanelColor;

            var raceView = BuildRaceView(panel);
            var classView = BuildClassView(panel);
            var customizeView = BuildCustomizeView(panel);
            var nameView = BuildNameView(panel);
            var confirmView = BuildConfirmView(panel);

            // Footer
            var footer = Node("Footer", canvasRt);
            Stretch(footer, 0.04f, 0.02f, 0.96f, 0.075f);
            var back = Button(footer, "BackButton", "Back", ButtonColor, out _);
            Stretch((RectTransform)back.transform, 0f, 0f, 0.32f, 1f);
            var next = Button(footer, "NextButton", "Next", AccentColor, out var nextLabel);
            Stretch((RectTransform)next.transform, 0.36f, 0f, 1f, 1f);
            nextLabel.color = new Color(0.15f, 0.1f, 0.02f);
            nextLabel.fontStyle = FontStyles.Bold;

            var controllerGo = new GameObject("CharacterCreation");
            var controller = controllerGo.AddComponent<CharacterCreationController>();
            Wire(controller, "_database", db);
            Wire(controller, "_stage", stage);
            Wire(controller, "_stepTitle", title);
            Wire(controller, "_stepCounter", counter);
            Wire(controller, "_backButton", back);
            Wire(controller, "_nextButton", next);
            Wire(controller, "_nextLabel", nextLabel);
            Wire(controller, "_raceView", raceView);
            Wire(controller, "_classView", classView);
            Wire(controller, "_customizeView", customizeView);
            Wire(controller, "_nameView", nameView);
            Wire(controller, "_confirmView", confirmView);
            return controller;
        }

        /// <summary>
        /// Portrait UI canvas shared by every scene: 1080×1920 reference, <see cref="CanvasScaler.ScreenMatchMode.Expand"/>
        /// so the whole reference area always fits (no overflow on wide / landscape screens), and a
        /// <see cref="RealmWardens.UI.SafeAreaFrame"/> child (notch + centred column) that UI goes into.
        /// </summary>
        public static RectTransform CreateCanvas(string name)
        {
            var canvasGo = new GameObject(name, typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var frame = Node("SafeArea", canvasGo.transform);
            Stretch(frame, 0f, 0f, 1f, 1f);
            frame.gameObject.AddComponent<RealmWardens.UI.SafeAreaFrame>();
            return frame;
        }

        private static RectTransform ViewRoot(RectTransform panel, string name)
        {
            var rt = Node(name, panel);
            Stretch(rt, 0f, 0f, 1f, 1f);
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 24, 24);
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rt;
        }

        private static RaceSelectView BuildRaceView(RectTransform panel)
        {
            var root = ViewRoot(panel, "RaceView");
            var list = OptionGrid(root, "Races", new Vector2(220f, 96f), 4, 100f, swatch: false);
            var desc = Text(root, "Description", "", 30, TextAlignmentOptions.TopLeft);
            Flexible(desc.gameObject);
            var view = root.gameObject.AddComponent<RaceSelectView>();
            Wire(view, "_races", list);
            Wire(view, "_description", desc);
            return view;
        }

        private static ClassSelectView BuildClassView(RectTransform panel)
        {
            var root = ViewRoot(panel, "ClassView");
            var list = OptionGrid(root, "Classes", new Vector2(220f, 76f), 4, 166f, swatch: false);
            var desc = Text(root, "Description", "", 26, TextAlignmentOptions.TopLeft);
            Flexible(desc.gameObject);

            var bars = Node("StatBars", root);
            var grid = bars.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(450f, 46f);
            grid.spacing = new Vector2(20f, 8f);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            Preferred(bars.gameObject, 154f);
            var barComponents = new Object[6];
            for (int i = 0; i < barComponents.Length; i++) barComponents[i] = Bar(bars, "Stat" + i);

            var view = root.gameObject.AddComponent<ClassSelectView>();
            Wire(view, "_classes", list);
            Wire(view, "_description", desc);
            WireArray(view, "_bars", barComponents);
            return view;
        }

        private static CustomizeView BuildCustomizeView(RectTransform panel)
        {
            var root = ViewRoot(panel, "CustomizeView");
            root.GetComponent<VerticalLayoutGroup>().spacing = 6f;
            string[] partNames = { "Body", "Face", "Hair", "Beard" };
            var cyclers = new Object[4];
            for (int i = 0; i < 4; i++) cyclers[i] = Cycler(root, partNames[i]);

            string[] colorNames = { "Skin", "Hair", "Eyes", "Outfit" };
            var swatchRows = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                var row = Node(colorNames[i] + "Colors", root);
                Preferred(row.gameObject, 58f);
                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 12f;
                h.childControlWidth = true;
                h.childControlHeight = true;
                h.childForceExpandWidth = false;
                h.childForceExpandHeight = true;
                var label = Text(row, "Title", colorNames[i], 28, TextAlignmentOptions.MidlineLeft);
                label.gameObject.AddComponent<LayoutElement>().preferredWidth = 150f;
                var swatches = OptionGrid(row, "Swatches", new Vector2(52f, 52f), 0, 58f, swatch: true);
                swatches.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1f;
                swatchRows[i] = swatches;
            }

            var randomize = Button(root, "RandomizeButton", "Randomize", ButtonColor, out _);
            Preferred(randomize.gameObject, 64f);

            var view = root.gameObject.AddComponent<CustomizeView>();
            WireArray(view, "_partRows", cyclers);
            WireArray(view, "_colorRows", swatchRows);
            Wire(view, "_randomize", randomize);
            return view;
        }

        private static NameView BuildNameView(RectTransform panel)
        {
            var root = ViewRoot(panel, "NameView");
            var label = Text(root, "Label", "What is your name, warden?", 34, TextAlignmentOptions.Center);
            Preferred(label.gameObject, 64f);

            var inputGo = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            inputGo.name = "NameInput";
            inputGo.transform.SetParent(root, false);
            Preferred(inputGo, 96f);
            var input = inputGo.GetComponent<TMP_InputField>();
            input.pointSize = 40f;
            foreach (var t in inputGo.GetComponentsInChildren<TMP_Text>(true))
            {
                t.font = s_font;
                t.fontSize = 40f;
                t.alignment = TextAlignmentOptions.Center;
            }
            if (input.placeholder is TMP_Text ph) ph.text = "Enter name...";
            input.lineType = TMP_InputField.LineType.SingleLine;

            var error = Text(root, "Error", "", 26, TextAlignmentOptions.Center);
            error.color = new Color(1f, 0.5f, 0.45f);
            Preferred(error.gameObject, 80f);

            var view = root.gameObject.AddComponent<NameView>();
            Wire(view, "_input", input);
            Wire(view, "_error", error);
            return view;
        }

        private static ConfirmView BuildConfirmView(RectTransform panel)
        {
            var root = ViewRoot(panel, "ConfirmView");
            var summary = Text(root, "Summary", "", 34, TextAlignmentOptions.Center);
            Flexible(summary.gameObject);
            var view = root.gameObject.AddComponent<ConfirmView>();
            Wire(view, "_summary", summary);
            return view;
        }

        // ───────────────────────── Widgets ─────────────────────────

        private static OptionList OptionGrid(RectTransform parent, string name, Vector2 cell, int columns, float height, bool swatch)
        {
            var rt = Node(name, parent);
            Preferred(rt.gameObject, height);
            var grid = rt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cell;
            grid.spacing = new Vector2(swatch ? 10f : 12f, 12f);
            grid.childAlignment = swatch ? TextAnchor.MiddleLeft : TextAnchor.UpperCenter;
            if (columns > 0)
            {
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = columns;
            }

            var template = Button(rt, "Template", "", swatch ? Color.white : ButtonColor, out _);
            if (swatch)
            {
                var outline = template.gameObject.AddComponent<Outline>();
                outline.effectColor = AccentColor;
                outline.effectDistance = new Vector2(5f, -5f);
                outline.enabled = false;
            }
            template.gameObject.SetActive(false);

            var list = rt.gameObject.AddComponent<OptionList>();
            Wire(list, "_template", template);
            return list;
        }

        private static OptionCycler Cycler(RectTransform parent, string title)
        {
            var row = Node(title + "Row", parent);
            Preferred(row.gameObject, 58f);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 12f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;

            var label = Text(row, "Title", title, 28, TextAlignmentOptions.MidlineLeft);
            label.gameObject.AddComponent<LayoutElement>().preferredWidth = 150f;
            var prev = Button(row, "Prev", "<", ButtonColor, out _);
            prev.gameObject.AddComponent<LayoutElement>().preferredWidth = 84f;
            var value = Text(row, "Value", "", 28, TextAlignmentOptions.Center);
            value.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var next = Button(row, "Next", ">", ButtonColor, out _);
            next.gameObject.AddComponent<LayoutElement>().preferredWidth = 84f;

            var cycler = row.gameObject.AddComponent<OptionCycler>();
            Wire(cycler, "_title", label);
            Wire(cycler, "_value", value);
            Wire(cycler, "_previous", prev);
            Wire(cycler, "_next", next);
            return cycler;
        }

        private static StatBar Bar(RectTransform parent, string name)
        {
            var rt = Node(name, parent);
            var label = Text(rt, "Label", "", 24, TextAlignmentOptions.MidlineLeft);
            Stretch(label.rectTransform, 0f, 0f, 0.38f, 1f);
            var track = Node("Track", rt);
            Stretch(track, 0.4f, 0.32f, 0.8f, 0.68f);
            track.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            var fill = Node("Fill", track);
            Stretch(fill, 0f, 0f, 0.5f, 1f);
            fill.gameObject.AddComponent<Image>().color = AccentColor;
            var value = Text(rt, "Value", "", 24, TextAlignmentOptions.MidlineRight);
            Stretch(value.rectTransform, 0.8f, 0f, 1f, 1f);

            var bar = rt.gameObject.AddComponent<StatBar>();
            Wire(bar, "_label", label);
            Wire(bar, "_value", value);
            Wire(bar, "_fill", fill);
            return bar;
        }

        private static Button Button(RectTransform parent, string name, string label, Color color, out TMP_Text text)
        {
            var rt = Node(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            button.colors = colors;

            text = Text(rt, "Label", label, 32, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, 0f, 0f, 1f, 1f);
            text.margin = new Vector4(10f, 4f, 10f, 4f);
            text.raycastTarget = false;
            return button;
        }

        private static TMP_Text Text(RectTransform parent, string name, string value, float size, TextAlignmentOptions align)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = s_font;
            t.text = value;
            t.fontSize = size;
            // Long words / translations shrink to fit (down to 65%) instead of spilling out of their box.
            t.enableAutoSizing = true;
            t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Round(size * 0.65f);
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.alignment = align;
            t.color = TextColor;
            t.richText = true;
            return t;
        }

        private static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Preferred(GameObject go, float height)
        {
            if (!go.TryGetComponent<LayoutElement>(out var le)) le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
        }

        private static void Flexible(GameObject go)
        {
            if (!go.TryGetComponent<LayoutElement>(out var le)) le = go.AddComponent<LayoutElement>();
            le.flexibleHeight = 1f;
        }

        // ───────────────────────── Wiring private [SerializeField]s ─────────────────────────

        public static void Wire(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[Setup] {target.GetType().Name} has no serialized field '{field}'.", target);
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void WireArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null || !prop.isArray)
            {
                Debug.LogError($"[Setup] {target.GetType().Name} has no serialized array '{field}'.", target);
                return;
            }
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
