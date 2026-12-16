#if UNITY_ANDROID
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClubHub
{
    internal sealed class ClubHubQuestPlayground : MonoBehaviour
    {
        readonly List<BoxCollider> bars = new();
        Transform pivot, seat;
        TextMesh prompt;
        float angle, speed;

        internal static ClubHubQuestPlayground InScene(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent<ClubHubQuestPlayground>(out var existing)) return existing;

            var playground = new GameObject("Quest Playground");
            SceneManager.MoveGameObjectToScene(playground, scene);
            playground.transform.position = new Vector3(-10f, 0f, 5f);
            return playground.AddComponent<ClubHubQuestPlayground>();
        }

        void Awake()
        {
            foreach (float x in new[] { -.55f, .55f })
                Piece("Ladder post", transform, new Vector3(x, 1.15f, 0), new Vector3(.10f, 2.3f, .12f), "Blue");
            for (float height = .45f; height <= 2.21f; height += .26f)
                Bar("Ladder rung", new Vector3(0, height, -.10f), 1.16f);

            foreach (float z in new[] { 1.1f, 4.1f })
                foreach (float x in new[] { -.62f, .62f })
                    Piece("Monkey bar post", transform, new Vector3(x, 1.05f, z), new Vector3(.11f, 2.1f, .11f), "Blue");
            foreach (float x in new[] { -.62f, .62f })
                Piece("Monkey bar rail", transform, new Vector3(x, 2.1f, 2.6f), new Vector3(.10f, .10f, 3.1f), "Blue");
            for (int i = 0; i <= 10; i++)
                Bar("Monkey bar", new Vector3(0, 2.08f, 1.1f + .30f * i), 1.2f);

            foreach (float x in new[] { -2.95f, -1.45f })
                Piece("Swing post", transform, new Vector3(x, 1.23f, 2.2f), new Vector3(.12f, 2.46f, .12f), "Red");
            Piece("Swing beam", transform, new Vector3(-2.2f, 2.43f, 2.2f), new Vector3(1.62f, .14f, .13f), "Red");
            pivot = new GameObject("Swing pivot").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(-2.2f, 2.4f, 2.2f);
            foreach (float x in new[] { -.29f, .29f })
                Piece("Swing rope", pivot, new Vector3(x, -.92f, 0), new Vector3(.035f, 1.84f, .035f), "Dark", true);
            seat = Piece("Swing seat", pivot, Vector3.down * 1.86f, new Vector3(.72f, .09f, .33f), "Gold", true).transform;

            var sign = new GameObject("Swing controls");
            sign.transform.SetParent(transform, false);
            sign.transform.localPosition = new Vector3(-2.2f, 1.27f, 2.2f);
            prompt = ClubHubSign.AddText(sign, .015f);
            prompt.text = "X to sit";
            sign.SetActive(false);
        }

        static BoxCollider Piece(string label, Transform parent, Vector3 position, Vector3 size, string color, bool trigger = false)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = label;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("ClubHubSpawn" + color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var collider = part.GetComponent<BoxCollider>();
            collider.isTrigger = trigger;
            return collider;
        }

        void Bar(string label, Vector3 position, float width)
        {
            bars.Add(Piece(label, transform, position, new Vector3(width, .065f, .065f), "Gold", true));
        }

        internal bool CanGrip(Vector3 point)
        {
            foreach (var bar in bars)
                if ((bar.ClosestPoint(point) - point).sqrMagnitude <= .15f * .15f) return true;
            return false;
        }

        internal Vector3 Seat => seat.position;

        internal bool ShowPrompt(Vector3 head, bool riding, bool menu)
        {
            Vector3 offset = head - pivot.position;
            bool nearby = Vector3.ProjectOnPlane(offset, Vector3.up).sqrMagnitude < 1.15f * 1.15f;
            prompt.gameObject.SetActive(!menu && (nearby || riding));
            prompt.text = riding ? "Left stick to swing\nX to stand" : "X to sit";
            Vector3 facing = Vector3.ProjectOnPlane(prompt.transform.position - head, Vector3.up);
            if (facing.sqrMagnitude > .001f) prompt.transform.rotation = Quaternion.LookRotation(facing);
            return nearby;
        }

        internal Vector3 Pump(float input)
        {
            float dt = Time.deltaTime;
            speed += (-5f * angle - .9f * speed + input * 3.2f) * dt;
            angle = Mathf.Clamp(angle + speed * dt, -.62f, .62f);
            pivot.localRotation = Quaternion.Euler(angle * Mathf.Rad2Deg, 0, 0);
            return seat.position;
        }

        internal void Park()
        {
            speed = angle = 0f;
            pivot.localRotation = Quaternion.identity;
        }
    }
}
#endif
