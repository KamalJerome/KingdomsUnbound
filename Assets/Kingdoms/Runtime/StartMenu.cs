using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Kingdoms.SceneMenuUI;

namespace Kingdoms
{
    public sealed class StartMenu : MonoBehaviour
    {
        const string VolumeKey = "kingdoms.masterVolume", FullscreenKey = "kingdoms.fullscreen";
        static readonly Vector2 Center = new(.5f, .5f);
        [SerializeField] KingdomCatalog catalog;
        [SerializeField] TMP_FontAsset heading, body;
        RectTransform main, settings, castleArtwork, cameraGuide;
        TextMeshProUGUI fullscreenText;
        Texture2D backdrop;

        public void Configure(KingdomCatalog data, TMP_FontAsset headingFont, TMP_FontAsset bodyFont)
        {
            catalog = data;
            heading = headingFont;
            body = bodyFont;
        }

        void Start()
        {
            gameObject.AddComponent<KingdomAudio>().StartAmbience(catalog.audioSettings);
            var root = (RectTransform)transform;
            AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1);
            if (PlayerPrefs.HasKey(FullscreenKey)) Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) != 0;
            var background = Rect(root, "Backdrop", Center, Vector2.zero, Vector2.zero);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            backdrop = CreateBackdrop();
            var gradient = background.gameObject.AddComponent<RawImage>();
            gradient.texture = backdrop;
            gradient.raycastTarget = false;

            var ornament = Rect(root, "Gold Frame", Center, Vector2.zero, Vector2.zero);
            ornament.anchorMin = Vector2.zero;
            ornament.anchorMax = Vector2.one;
            ornament.offsetMin = new Vector2(24, 24);
            ornament.offsetMax = new Vector2(-24, -24);
            Rule(ornament, new(.5f, 1), new(1, 1), true);
            Rule(ornament, new(.5f, 0), new(1, 0), true);
            Rule(ornament, new(0, .5f), new(0, 1), false);
            Rule(ornament, new(1, .5f), new(1, 1), false);

            castleArtwork = Rect(root, "Castle Artwork", Center, new(287, -8), new(760, 620));
            var hero = catalog.buildings.First(item => item.id == "castle").heroPreviews.LastOrDefault();
            Art(Rect(castleArtwork, "Castle", Center, Vector2.zero, Vector2.zero), hero, Color.white);
            BuildCameraGuide(root);

            var column = Rect(root, "Menu", Center, new(-399, 1), new(426, 550));
            var crown = Rect(column, "Crown", Center, new(0, 214), new(58, 56));
            Art(Rect(crown, "Emblem", Center, Vector2.zero, Vector2.zero), catalog.crownEmblem, Gold);
            var title = Label(Rect(column, "Game Title", Center, new(0, 112), new(424, 145)), heading, "Kingdoms\nUnbound", 62);
            title.lineSpacing = -13;
            Surface(Rect(column, "Title Rule", Center, new(0, 27), new(254, 1)), Gold);

            main = Rect(column, "Main Actions", Center, new(0, -109), new(284, 212));
            ActionButton(main, "Start Game", 63, () => GameScenes.Open(GameScenes.Kingdom), true);
            ActionButton(main, "Settings", 0, () => ShowSettings(true));
            ActionButton(main, "Exit", -63, Exit);
            settings = Rect(column, "Settings Controls", Center, new(0, -111), new(302, 220));
            Label(Rect(settings, "Master Volume", Center, new(0, 74), new(278, 30)), body, "Master volume", 19);
            var slider = DefaultControls.CreateSlider(new DefaultControls.Resources()).GetComponent<Slider>();
            var sliderRect = (RectTransform)slider.transform;
            sliderRect.SetParent(settings, false);
            sliderRect.anchorMin = sliderRect.anchorMax = Center;
            sliderRect.anchoredPosition = new Vector2(0, 43);
            sliderRect.sizeDelta = new Vector2(274, 19);
            sliderRect.Find("Background").GetComponent<Image>().color = new Color(.26f, .19f, .14f);
            slider.fillRect.GetComponent<Image>().color = Wine;
            slider.handleRect.GetComponent<Image>().color = Gold;
            slider.SetValueWithoutNotify(AudioListener.volume);
            slider.onValueChanged.AddListener(value =>
            {
                AudioListener.volume = value;
                PlayerPrefs.SetFloat(VolumeKey, value);
                PlayerPrefs.Save();
            });
            fullscreenText = ActionButton(settings, "Fullscreen", -10, ToggleFullscreen);
            ActionButton(settings, "Back", -73, () => ShowSettings(false));
            ShowSettings(false);
        }

        void BuildCameraGuide(RectTransform root)
        {
            const int width = 510, height = 306;
            var topLeft = new Vector2(0, 1);
            cameraGuide = Rect(root, "Camera Controls", Center, new(287, -8), new(width, height));
            Surface(cameraGuide, Gold);
            Surface(GuideRect("Inset", 1, 1, width - 2, height - 2), Dark);
            Surface(GuideRect("Header", 1, 1, width - 2, 51), Wine);
            GuideLabel("Camera controls", 22, 16, 4, width - 32, 45, heading);
            var rows = new (string action, string keys)[]
            {
                ("Pan", "WASD or middle-drag"),
                ("Orbit / Tilt", "Arrow keys or Shift + middle-drag"),
                ("Zoom", "Scroll, Z, or Shift + Z"),
                ("Focus", "F"),
                ("Grid view", "G")
            };
            for (int i = 0; i < rows.Length; i++)
            {
                int y = 64 + i * 44;
                GuideLabel(rows[i].action, 18, 16, y, 128, 35, heading).color = Gold;
                GuideLabel(rows[i].keys, 18, 153, y, 340, 35, body);
                if (i < rows.Length - 1)
                    Surface(GuideRect("Row Rule", 16, y + 40, width - 32, 1),
                        new Color(Gold.r, Gold.g, Gold.b, .25f));
            }

            TextMeshProUGUI GuideLabel(string text, int size, int x, int y, int w, int h, TMP_FontAsset font)
            {
                var label = Label(GuideRect(text, x, y, w, h), font, text, size);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                return label;
            }

            RectTransform GuideRect(string name, int x, int y, int w, int h)
            {
                var rect = Rect(cameraGuide, name, topLeft, Vector2.zero, new(w, h));
                rect.pivot = topLeft;
                rect.anchoredPosition = new Vector2(x, -y);
                return rect;
            }
        }

        static void Rule(RectTransform parent, Vector2 anchor, Vector2 stretch, bool horizontal)
        {
            var rect = Rect(parent, "Frame Rule", anchor, Vector2.zero, Vector2.zero);
            rect.anchorMin = horizontal ? new Vector2(0, anchor.y) : new Vector2(anchor.x, 0);
            rect.anchorMax = stretch;
            rect.sizeDelta = horizontal ? new Vector2(0, 1) : new Vector2(1, 0);
            Surface(rect, new Color(Gold.r, Gold.g, Gold.b, .47f));
        }

        TextMeshProUGUI ActionButton(RectTransform panel, string text, float y, Action action, bool mainAction = false)
        {
            var rect = Rect(panel, text, Center, new(0, y), new(284, 51));
            Button(rect, action, mainAction ? Wine : new Color(.23f, .16f, .12f));
            Surface(Rect(rect, "Gold Rule", new(.5f, 0), new(0, .5f), new(282, 1)), Gold);
            return Label(Rect(rect, "Label", Center, Vector2.zero, new(270, 47)), heading, text, 23);
        }

        void ShowSettings(bool show)
        {
            main.gameObject.SetActive(!show);
            settings.gameObject.SetActive(show);
            castleArtwork.gameObject.SetActive(!show);
            cameraGuide.gameObject.SetActive(show);
            fullscreenText.text = $"Fullscreen  {(PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0 ? "On" : "Off")}";
        }

        void ToggleFullscreen()
        {
            bool enabled = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 0;
            PlayerPrefs.SetInt(FullscreenKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            Screen.fullScreen = enabled;
            ShowSettings(true);
        }

        static void Exit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static Texture2D CreateBackdrop()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var offset = new Vector2((x / 127f - .70f) * 1.45f, y / 127f - .5f);
                float light = Mathf.Pow(Mathf.Clamp01(1 - offset.magnitude * 1.55f), 1.55f);
                pixels[y * size + x] = Color.Lerp(new Color(.075f, .057f, .044f), new Color(.30f, .22f, .15f), light);
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        void OnDestroy() { if (backdrop) Destroy(backdrop); }
    }
}
