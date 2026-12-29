using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UIElements;

namespace ProjectRuins.UI
{
    internal sealed class HudPanel : System.IDisposable
    {
        private readonly UIDocument document;
        private readonly PanelSettings panel;
        private readonly FontAsset font;
        public VisualElement Root { get; }

        public HudPanel(Transform parent, string name, string asset)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("IntersectionTheme");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 900);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            var host = new GameObject(name);
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = Resources.Load<VisualTreeAsset>(asset);
            host.SetActive(true);
            Root = document.rootVisualElement.Q("hud");
            // Read the Windows system face at runtime. No font binary is shipped with the project.
            string folder = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Fonts);
            string path = System.IO.Path.Combine(folder, "malgun.ttf");
            if (System.IO.File.Exists(path))
                font = FontAsset.CreateFontAsset(path, 0, 64, 7, GlyphRenderMode.SDFAA, 1024, 1024);
            Root.style.unityTextGenerator = TextGeneratorType.Standard;
            if (font) Root.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
        }

        public void Dispose()
        {
            if (document)
            {
                document.gameObject.SetActive(false);
                Object.Destroy(document.gameObject);
            }
            Object.Destroy(panel);
            if (font) Object.Destroy(font);
        }
    }
}
