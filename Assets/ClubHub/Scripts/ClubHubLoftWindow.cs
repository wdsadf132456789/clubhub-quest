using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ClubHub
{
    internal sealed class ClubHubLoftWindow : MonoBehaviour
    {
        Material grass, sky, trees;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= AddWindow;
            SceneManager.sceneLoaded += AddWindow;
        }

        static void AddWindow(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "LoftDorm") return;
            var frame = GameObject.Find("Window frame");
            var shader = Resources.Load<Shader>("ClubHubScenery");
            var texture = Resources.Load<Texture2D>("LoftTree");
            if (!frame || !shader || !texture) return;

            foreach (var item in scene.GetRootGameObjects())
            {
                if (item.name != "End wall" || item.transform.position.z < 0) continue;
                var scenery = new GameObject("Loft window and meadow");
                SceneManager.MoveGameObjectToScene(scenery, scene);
                scenery.AddComponent<ClubHubLoftWindow>().Create(item, frame, shader, texture);
                break;
            }
        }

        void Create(GameObject wall, GameObject frame, Shader shader, Texture2D texture)
        {
            var wallRenderer = wall.GetComponent<MeshRenderer>();
            var frameRenderer = frame.GetComponent<MeshRenderer>();
            Bounds bounds = wallRenderer.bounds, opening = frameRenderer.bounds;
            wallRenderer.enabled = frameRenderer.enabled = false;
            foreach (var item in gameObject.scene.GetRootGameObjects())
                if (item.name == "Painted skyline" || item.name == "Skyline silhouette")
                    item.SetActive(false);

            float left = opening.min.x, right = opening.max.x;
            float bottom = opening.min.y, top = opening.max.y;
            float front = bounds.center.z, depth = bounds.size.z;
            var wallMaterial = wallRenderer.sharedMaterial;
            var frameMaterial = frameRenderer.sharedMaterial;
            WallPiece(bounds.min.x, left, bounds.min.y, bounds.max.y, front, depth, wallMaterial);
            WallPiece(right, bounds.max.x, bounds.min.y, bounds.max.y, front, depth, wallMaterial);
            WallPiece(left, right, bounds.min.y, bottom, front, depth, wallMaterial);
            WallPiece(left, right, top, bounds.max.y, front, depth, wallMaterial);
            float trim = opening.min.z;
            WallPiece(left, right, bottom - .04f, bottom + .07f, trim, depth, frameMaterial);
            WallPiece(left, right, top - .07f, top + .04f, trim, depth, frameMaterial);
            WallPiece(left - .04f, left + .07f, bottom, top, trim, depth, frameMaterial);
            WallPiece(right - .07f, right + .04f, bottom, top, trim, depth, frameMaterial);

            grass = new Material(shader);
            grass.SetColor("_BaseColor", new Color(.36f, .59f, .26f));
            sky = new Material(shader);
            sky.SetColor("_BaseColor", new Color(.53f, .77f, .89f));
            trees = new Material(shader);
            trees.SetTexture("_BaseMap", texture);
            Piece("Grass plane", PrimitiveType.Quad, new Vector3(3, -.25f, 19),
                new Vector3(46, 34, 1), grass).rotation = Quaternion.Euler(90, 0, 0);
            Piece("Sky backdrop", PrimitiveType.Quad, new Vector3(3, 10, 34),
                new Vector3(50, 23, 1), sky);
            for (int i = 0; i < 13; i++)
            {
                float size = 2.8f + (i % 4) * .54f;
                Piece("Tree cutout", PrimitiveType.Quad,
                    new Vector3(-12 + i * 2.5f, size * .44f - .25f, 8 + (i * 3 % 8)),
                    new Vector3(size, size, 1), trees).rotation = Quaternion.Euler(0, (i % 3 - 1) * 13, 0);
            }
        }

        void WallPiece(float left, float right, float bottom, float top, float z, float depth, Material material) =>
            Piece("Window surround", PrimitiveType.Cube, new Vector3((left + right) * .5f, (bottom + top) * .5f, z),
                new Vector3(right - left, top - bottom, depth), material);

        Transform Piece(string label, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
        {
            var item = GameObject.CreatePrimitive(shape);
            item.name = label;
            var collider = item.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            item.transform.SetParent(transform, false);
            item.transform.SetPositionAndRotation(position, Quaternion.identity);
            item.transform.localScale = scale;
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return item.transform;
        }

        void OnDestroy()
        {
            if (grass) Destroy(grass);
            if (sky) Destroy(sky);
            if (trees) Destroy(trees);
        }
    }
}
