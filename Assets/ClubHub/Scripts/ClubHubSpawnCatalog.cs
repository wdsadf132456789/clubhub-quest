using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClubHub
{
    internal static class ClubHubSpawnCatalog
    {
        internal static readonly string[] Names =
            { "Apple", "Ball", "Cube", "Puck", "Bottle", "Pillow", "Crate", "NPC" };
        static readonly List<GameObject> spawned = new();
        static int nextProp = -1;

        static Material Material(string name) =>
            Resources.Load<Material>("ClubHubSpawn" + name);

        internal static void Spawn(int index, Vector3 position, Scene scene, Vector3 facing = default)
        {
            spawned.RemoveAll(item => !item);
            if (spawned.Count >= 24) return;
            var item = Create(index, position, scene);
            if (index == 7 && facing.sqrMagnitude > .01f) item.transform.rotation = Quaternion.LookRotation(facing);
            spawned.Add(item);
        }

        internal static void AddDeskApple(Scene scene)
        {
            if (GameObject.Find("Dorm desk apple")) return;
            var desk = GameObject.Find("Desk top");
            if (!desk) return;
            var top = desk.GetComponent<Renderer>().bounds;
            Create(0, new Vector3(top.center.x + .50f, top.max.y + .10f, top.center.z - .21f), scene)
                .name = "Dorm desk apple";
        }

        static GameObject Create(int index, Vector3 position, Scene scene)
        {
            var root = new GameObject(Names[index]);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = position;
            if (index == 7)
            {
                var dummy = new GameObject("Mannequin");
                dummy.transform.SetParent(root.transform, false);
                dummy.transform.localPosition = Vector3.up * .9f;
                dummy.AddComponent<ClubHubLocalAvatar>().Initialize(AvatarLook.Read());
                var head = root.AddComponent<SphereCollider>();
                head.center = Vector3.up * .9f;
                head.radius = .15f;
                var torso = root.AddComponent<CapsuleCollider>();
                torso.center = Vector3.up * .43f;
                torso.radius = .2f;
                torso.height = .56f;
                return root;
            }

            var shape = index switch
            {
                0 or 1 or 5 => PrimitiveType.Sphere,
                3 or 4 => PrimitiveType.Cylinder,
                _ => PrimitiveType.Cube
            };
            Vector3 size = index switch
            {
                0 => new Vector3(.16f,.15f,.16f), 1 => Vector3.one * .24f,
                3 => new Vector3(.19f,.032f,.19f), 4 => new Vector3(.11f,.12f,.11f),
                5 => new Vector3(.36f,.13f,.26f), 6 => Vector3.one * .30f, _ => Vector3.one * .19f
            };
            var colors = new[] { "Red", "Gold", "Blue", "Dark", "Blue", "Red", "Gold" };
            Part(root, shape, Vector3.zero, size, colors[index]);
            if (index == 0)
                Part(root, PrimitiveType.Cube, Vector3.up * .079f, new Vector3(.014f,.035f,.014f), "Dark", false);
            if (index == 4)
                Part(root, PrimitiveType.Cylinder, Vector3.up * .13f, new Vector3(.06f,.025f,.06f), "Gold");
            var body = root.AddComponent<Rigidbody>();
            body.mass = index == 6 ? .65f : .2f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            root.AddComponent<ClubHubProp>().SetRuntimeId(nextProp--);
            return root;
        }

        static void Part(GameObject root, PrimitiveType shape, Vector3 pos, Vector3 scale, string color, bool solid = true)
        {
            var item = GameObject.CreatePrimitive(shape);
            item.transform.SetParent(root.transform, false);
            item.transform.localPosition = pos;
            item.transform.localScale = scale;
            var material = Material(color);
            if (material) item.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid)
            {
                var collider = item.GetComponent<Collider>();
                collider.enabled = false;
                Object.Destroy(collider);
            }
        }
    }
}
