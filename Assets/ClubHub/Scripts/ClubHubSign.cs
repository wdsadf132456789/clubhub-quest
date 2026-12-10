using UnityEngine;

namespace ClubHub
{
    public sealed class ClubHubSign : MonoBehaviour
    {
        [SerializeField] string caption;
        [SerializeField] float size = .05f;

        static Material worldTextMaterial;

        static void SetFontTexture(Font font)
        {
            if (worldTextMaterial && font == Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"))
                worldTextMaterial.mainTexture = font.material.mainTexture;
        }

        public static void SetFittedText(TextMesh label, string value, float size, float width, float height)
        {
            label.characterSize = size;
            label.text = value;
            Vector3 bounds = label.GetComponent<MeshRenderer>().localBounds.size;
            if (bounds.x > 0 && bounds.y > 0)
                label.characterSize *= Mathf.Min(1f, width / bounds.x, height / bounds.y);
        }

        public static TextMesh AddText(GameObject target, float size)
        {
            var text = target.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font)
            {
                var renderer = target.GetComponent<MeshRenderer>();
                if (!worldTextMaterial)
                {
                    var shader = Shader.Find("ClubHub/World Text");
                    if (shader)
                    {
                        worldTextMaterial = new Material(shader);
                        Font.textureRebuilt -= SetFontTexture;
                        Font.textureRebuilt += SetFontTexture;
                    }
                }
                SetFontTexture(text.font);
                renderer.sharedMaterial = worldTextMaterial ? worldTextMaterial : text.font.material;
            }
            text.fontSize = 48;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.richText = false;
            return text;
        }

        void Awake() => AddText(gameObject, size).text = caption;
    }
}
