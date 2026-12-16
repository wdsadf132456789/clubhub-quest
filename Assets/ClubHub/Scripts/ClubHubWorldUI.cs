using UnityEngine;
using UnityEngine.Rendering;

namespace ClubHub
{
    internal static class ClubHubWorldUI
    {
        static Sprite panel, button;
#if UNITY_ANDROID
        static Material panelMaterial;
#endif

        internal static TextMesh Caption(Transform parent, string name, float y, float size, Color color)
        {
            var label = new GameObject(name);
            label.transform.SetParent(parent, false);
            label.transform.localPosition = new Vector3(0,y,0);
            var text = ClubHubSign.AddText(label, size);
            text.color = color;
            return text;
        }

        static Sprite Slice(Rect pixels)
        {
            var atlas = Resources.Load<Texture2D>("ClubHubInterface");
            if (!atlas) return null;
            var scale = new Vector2(atlas.width / 1774f, atlas.height / 887f);
            var rect = new Rect(pixels.x * scale.x, (887 - pixels.yMax) * scale.y,
                pixels.width * scale.x, pixels.height * scale.y);
            return Sprite.Create(atlas, rect, Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        }

        internal static void AddPanel(Transform parent, Vector3 position, float width, float height)
        {
            if (!panel) panel = Slice(new Rect(903, 384, 555, 425));
            AddSurface("Interface panel", parent, panel, position, width, height);
        }

        internal static void AddButton(Transform parent, Vector3 position, float width, float height)
        {
            if (!button) button = Slice(new Rect(347, 24, 295, 85));
            AddSurface("Button artwork", parent, button, position, width, height);
        }

        static void AddSurface(string name, Transform parent, Sprite sprite, Vector3 position, float width, float height)
        {
            if (!sprite) return;
            var surface = new GameObject(name).AddComponent<SpriteRenderer>();
            surface.transform.SetParent(parent, false);
            surface.transform.localPosition = position;
            surface.sprite = sprite;
#if UNITY_ANDROID
            // Write depth inside the frame so signs across the room cannot draw over the menu.
            if (!panelMaterial) panelMaterial = new Material(Resources.Load<Shader>("ClubHubScenery"));
            surface.sharedMaterial = panelMaterial;
#endif
            Vector3 size = sprite.bounds.size;
            surface.transform.localScale = new Vector3(width / size.x, height / size.y, 1);
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
        }
    }
}
