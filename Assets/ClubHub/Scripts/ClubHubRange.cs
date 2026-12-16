using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ClubHub
{
    // Shooting Range: three blasters on the firing counter, pop-up targets downrange and a 60 second round.
    // Built at runtime with vertex-colour meshes, pooled effects and no realtime lights or shadows.
    public sealed class ClubHubRange : MonoBehaviour
    {
        internal const string SceneName = "ShootingRange";
        const float RoundLength = 60f, Cooldown = .16f, Reach = 40f;
        static readonly Color Ink = new(.11f,.13f,.2f), Steel = new(.42f,.47f,.56f), Glow = new(1f,.62f,.16f),
            Hot = new(1f,.27f,.18f), Cream = new(1f,.96f,.88f), Lime = new(.6f,1f,.35f);

        sealed class Target
        {
            public Transform root, pivot, face;
            public BoxCollider collider;
            public Vector3 home;
            public float radius, swing, speed, phase, fall, upAt;
            public int tier;
            public bool start, down;
        }

        sealed class Blaster
        {
            public Rigidbody body;
            public Vector3 stand;
            public Quaternion standRotation;
            public AudioSource sound;
            public GameObject flash;
            public float returnAt, cooled, flashOff;
        }

        internal static ClubHubRange Active { get; private set; }

        readonly List<Mesh> meshes = new();
        readonly List<Target> targets = new();
        readonly Dictionary<Collider, Target> lookup = new();
        readonly List<Blaster> blasters = new();
        readonly LineRenderer[] tracers = new LineRenderer[4];
        readonly float[] tracerOff = new float[4];
        readonly Transform[] sparks = new Transform[6];
        readonly float[] sparkAge = new float[6];
        readonly int[] best = new int[1];
        readonly RaycastHit[] hits = new RaycastHit[8];
        Material finish, beam;
        AudioClip shot;
        AudioSource bell;
        TextMesh board, startLabel;
        int score, nextTracer, nextSpark, shown = -1;
        float roundEnd, lastWhole = -1;
        bool running;

        internal int[] Best => best;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
            Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        // The Android bake adds the activity object. Editor play, desktop and PCVR builds create it here.
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != SceneName) return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<ClubHubRange>(true)) return;
            var game = new GameObject(SceneName + " activity");
            SceneManager.MoveGameObjectToScene(game, scene);
            game.AddComponent<ClubHubRange>();
        }

        internal static bool IsBlaster(Rigidbody body) => Active && body && Active.Find(body) != null;

        Blaster Find(Rigidbody body)
        {
            foreach (var b in blasters) if (b.body == body) return b;
            return null;
        }

        // Fires the held blaster. Without an aim ray the shot leaves the muzzle along the barrel.
        internal static bool Fire(Rigidbody body, Ray? aim = null) => Active && Active.Shoot(body, aim);

        Mesh Model(AvatarMesh builder)
        {
            var mesh = new Mesh();
            builder.Finish(mesh);
            meshes.Add(mesh);
            return mesh;
        }

        GameObject Part(string title, Mesh mesh, Transform parent)
        {
            var item = new GameObject(title);
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return item;
        }

        void Awake() => Active = this;

        void OnDestroy()
        {
            if (Active == this) Active = null;
            if (!Application.isPlaying) return;
            foreach (var mesh in meshes) Destroy(mesh);
            if (finish) Destroy(finish);
            if (beam) Destroy(beam);
            if (shot) Destroy(shot);
        }

        void Start()
        {
            finish = new Material(Resources.Load<Shader>("ClubHubWear"));
            bell = gameObject.AddComponent<AudioSource>();
            bell.clip = Resources.Load<AudioClip>("AtlasBell");
            bell.volume = .35f;
            bell.playOnAwake = false;
            shot = Pew();
            Guns();
            Effects();
            Targets();
            var panel = new GameObject("Range score");
            panel.transform.SetParent(transform, false);
            panel.transform.position = new Vector3(0, 2.72f, -3.02f);
            board = ClubHubSign.AddText(panel, .08f);
            Board();
        }

        // Short descending zap. Generated once so the build carries no extra audio asset.
        static AudioClip Pew()
        {
            const int rate = 22050;
            int count = (int)(rate * .14f);
            var data = new float[count];
            float phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                phase += Mathf.Lerp(1700f, 260f, Mathf.Sqrt(t)) / rate;
                float wave = (phase % 1f) < .5f ? 1f : -1f;
                data[i] = wave * .32f * (1 - t) * (1 - t);
            }
            var clip = AudioClip.Create("ClubHub blaster", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Guns()
        {
            var gun = new AvatarMesh();
            gun.Ball(new(0, .035f, .07f), new(.042f, .05f, .16f), Ink);
            gun.Ball(new(0, .088f, .05f), new(.014f, .022f, .11f), Glow);
            gun.Stroke(new(0, .05f, .14f), new(0, .05f, .27f), .021f, Steel);
            gun.Band(new(0, .05f, .2f), .02f, .03f, .03f, Glow);
            gun.Stroke(new(0, .01f, -.02f), new(0, -.12f, -.06f), .028f, Ink);
            gun.Dot(new(0, -.018f, .035f), .014f, Steel);
            gun.Dot(new(.04f, .045f, -.06f), .012f, Lime);
            var mesh = Model(gun);
            var spark = new AvatarMesh();
            spark.Star(Vector3.zero, .06f, 5, Glow, .35f);
            spark.Dot(Vector3.zero, .025f, Cream);
            var flashMesh = Model(spark);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root.name != "Blaster" || !root.TryGetComponent<Rigidbody>(out var body)) continue;
                root.transform.localScale = Vector3.one;
                if (root.TryGetComponent<MeshFilter>(out var filter)) filter.sharedMesh = mesh;
                if (root.TryGetComponent<MeshRenderer>(out var renderer))
                {
                    renderer.sharedMaterial = finish;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                foreach (var old in root.GetComponents<Collider>()) if (old is not BoxCollider) Destroy(old);
                if (!root.TryGetComponent<BoxCollider>(out var box)) box = root.AddComponent<BoxCollider>();
                box.center = new Vector3(0, -.02f, .08f);
                box.size = new Vector3(.09f, .24f, .42f);
                body.mass = .8f;
                var sound = root.AddComponent<AudioSource>();
                sound.clip = shot;
                sound.playOnAwake = false;
                sound.spatialBlend = .85f;
                sound.volume = .55f;
                sound.minDistance = 1.5f;
                var flash = Part("Muzzle flash", flashMesh, root.transform);
                flash.transform.localPosition = new Vector3(0, .05f, .3f);
                flash.SetActive(false);
                // Rest level on the counter with the grip just touching it.
                var rest = root.transform.position + Vector3.up * .02f;
                body.position = rest;
                blasters.Add(new Blaster { body = body, stand = rest, standRotation = Quaternion.identity,
                    sound = sound, flash = flash });
            }
        }

        void Effects()
        {
            beam = new Material(Resources.Load<Shader>("ClubHubScenery"));
            beam.SetColor("_BaseColor", new Color(1f, .78f, .35f));
            for (int i = 0; i < tracers.Length; i++)
            {
                var line = new GameObject("Blaster tracer").AddComponent<LineRenderer>();
                line.transform.SetParent(transform, false);
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.widthMultiplier = .018f;
                line.sharedMaterial = beam;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.enabled = false;
                tracers[i] = line;
            }
            var pop = new AvatarMesh();
            pop.Star(Vector3.zero, .16f, 6, Glow, .4f);
            pop.Dot(Vector3.zero, .06f, Cream);
            var mesh = Model(pop);
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = Part("Hit spark", mesh, transform).transform;
                sparks[i].gameObject.SetActive(false);
            }
        }

        void Targets()
        {
            // Three lanes: a close plate, a swinging middle plate and a small far plate.
            float[] lanes = { -3.5f, 0, 3.5f };
            for (int i = 0; i < 3; i++)
            {
                float x = lanes[i];
                AddTarget(new Vector3(x, 0, .5f), 1.05f, .3f, 1, 0, 0);
                AddTarget(new Vector3(x, 0, 4.8f), 1.35f, .26f, 2, .9f, .75f + .15f * i);
                AddTarget(new Vector3(x, 0, 10.2f), 1.75f, .22f, 3, 0, 0);
            }
            // Two runners cross the whole range.
            AddTarget(new Vector3(0, 0, 7.4f), .8f, .24f, 3, 4.6f, .42f);
            AddTarget(new Vector3(0, 0, 8.6f), 2.35f, .2f, 4, 4.6f, -.55f);
            var start = AddTarget(new Vector3(5.75f, 0, -4.7f), 1.05f, .27f, 0, 0, 0);
            start.start = true;
            var label = new GameObject("Start label");
            label.transform.SetParent(start.face, false);
            label.transform.localPosition = new Vector3(0, .1f, 0);
            label.transform.localRotation = Quaternion.Euler(90, 0, 0);
            startLabel = ClubHubSign.AddText(label, .05f);
            startLabel.color = Ink;
            ClubHubSign.SetFittedText(startLabel, "START", .05f, .4f, .14f);
        }

        Target AddTarget(Vector3 at, float height, float radius, int tier, float swing, float speed)
        {
            var root = new GameObject(tier == 0 ? "Start plate" : "Range target").transform;
            root.SetParent(transform, false);
            root.position = at;
            var post = new AvatarMesh();
            post.Band(new(0, .02f, 0), .04f, .22f, .16f, Ink);
            post.Stroke(new(0, .03f, 0), new(0, height - .02f, 0), .022f, Steel);
            Part("Target post", Model(post), root);
            var pivot = new GameObject("Target hinge").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(0, height - radius - .04f, 0);
            var plate = new AvatarMesh();
            Color a = tier == 0 ? Lime : Cream, b = tier == 0 ? Glow : Hot;
            plate.Band(Vector3.zero, .03f, radius + .02f, radius + .02f, Ink, 1, 24);
            plate.Band(new(0, .02f, 0), .03f, radius, radius, a, 1, 24);
            plate.Band(new(0, .035f, 0), .03f, radius * .7f, radius * .7f, b, 1, 24);
            plate.Band(new(0, .05f, 0), .03f, radius * .42f, radius * .42f, a, 1, 20);
            plate.Band(new(0, .065f, 0), .03f, radius * .18f, radius * .18f, b, 1, 16);
            var face = Part("Target plate", Model(plate), pivot).transform;
            face.localPosition = new Vector3(0, radius + .04f, 0);
            face.localRotation = Quaternion.Euler(-90, 0, 0);
            var box = face.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(radius * 2 + .04f, .16f, radius * 2 + .04f);
            box.center = new Vector3(0, .03f, 0);
            var target = new Target { root = root, pivot = pivot, face = face, collider = box, home = at,
                radius = radius, tier = tier, swing = swing, speed = speed, phase = at.z };
            targets.Add(target);
            lookup[box] = target;
            return target;
        }

        bool Shoot(Rigidbody body, Ray? aim)
        {
            var gun = Find(body);
            if (gun == null || Time.time < gun.cooled) return false;
            gun.cooled = Time.time + Cooldown;
            var muzzle = body.transform.TransformPoint(0, .05f, .3f);
            var ray = aim ?? new Ray(muzzle, body.transform.forward);
            Vector3 end = ray.GetPoint(Reach);
            Target struck = null;
            int count = Physics.RaycastNonAlloc(ray, hits, Reach, ~(1 << 2), QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance >= nearest || hit.rigidbody == body) continue;
                nearest = hit.distance;
                end = hit.point;
                lookup.TryGetValue(hit.collider, out struck);
            }
            gun.sound.pitch = Random.Range(.94f, 1.06f);
            gun.sound.Play();
            gun.flash.SetActive(true);
            gun.flash.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 72f));
            gun.flashOff = Time.time + .045f;
            var line = tracers[nextTracer];
            tracerOff[nextTracer] = Time.time + .06f;
            nextTracer = (nextTracer + 1) % tracers.Length;
            line.SetPosition(0, muzzle);
            line.SetPosition(1, end);
            line.enabled = true;
            if (nearest < float.MaxValue) Spark(end);
            if (struck != null) Hit(struck, end);
            return true;
        }

        void Spark(Vector3 at)
        {
            var item = sparks[nextSpark];
            sparkAge[nextSpark] = Time.time;
            nextSpark = (nextSpark + 1) % sparks.Length;
            item.position = at;
            item.rotation = Quaternion.Euler(0, 0, Random.Range(0, 60f));
            item.localScale = Vector3.one * .3f;
            item.gameObject.SetActive(true);
        }

        void Hit(Target target, Vector3 point)
        {
            if (target.down) return;
            if (target.start)
            {
                if (!running) StartRound();
                return;
            }
            var local = target.face.InverseTransformPoint(point);
            float off = new Vector2(local.x, local.z).magnitude / target.radius;
            int ring = off < .2f ? 3 : off < .45f ? 2 : 1;
            int points = ring * target.tier;
            target.down = true;
            target.collider.enabled = false;
            target.upAt = Time.time + (running ? 1.4f : 2.2f);
            if (running)
            {
                score += points;
                if (score > best[0]) best[0] = score;
                Board();
            }
            bell.pitch = .9f + .12f * ring + (running ? .03f * target.tier : 0);
            bell.Play();
        }

        void StartRound()
        {
            running = true;
            score = 0;
            roundEnd = Time.time + RoundLength;
            foreach (var t in targets) Raise(t);
            bell.pitch = 1.5f;
            bell.Play();
            Board();
        }

        void Raise(Target t)
        {
            t.down = false;
            t.upAt = 0;
            t.collider.enabled = true;
        }

        void Board()
        {
            if (!board) return;
            int left = running ? Mathf.CeilToInt(Mathf.Max(0, roundEnd - Time.time)) : 0;
            string status = running ? $"SCORE {score}     TIME {left}" :
                shown >= 0 ? $"FINAL {shown}     shoot START to go again" : "Grab a blaster and shoot START";
            ClubHubSign.SetFittedText(board, $"SHOOTING RANGE     BEST {best[0]}\n{status}", .1f, 5.6f, .62f);
            if (startLabel) ClubHubSign.SetFittedText(startLabel, running ? left.ToString() : "START", .05f, .4f, .14f);
        }

        internal void Merge(int[] values)
        {
            if (values == null || values.Length != 1 || values[0] <= best[0] || values[0] > 9999) return;
            best[0] = values[0];
            Board();
        }

        void Update()
        {
            float now = Time.time;
            foreach (var t in targets)
            {
                if (t.swing > 0)
                    t.root.position = t.home + Vector3.right * (t.swing * Mathf.Sin(now * t.speed + t.phase));
                if (t.down && now >= t.upAt) Raise(t);
                float goal = t.down ? 84f : 0f;
                if (!Mathf.Approximately(t.fall, goal))
                {
                    t.fall = Mathf.MoveTowards(t.fall, goal, Time.deltaTime * (t.down ? 900f : 320f));
                    t.pivot.localRotation = Quaternion.Euler(t.fall, 0, 0);
                }
            }
            if (running)
            {
                float whole = Mathf.Ceil(roundEnd - now);
                if (whole != lastWhole) { lastWhole = whole; Board(); }
                if (now >= roundEnd)
                {
                    running = false;
                    shown = score;
                    if (score > best[0]) best[0] = score;
                    bell.pitch = .75f;
                    bell.Play();
                    Board();
                }
            }
            for (int i = 0; i < tracers.Length; i++)
                if (tracers[i].enabled && now >= tracerOff[i]) tracers[i].enabled = false;
            for (int i = 0; i < sparks.Length; i++)
            {
                if (!sparks[i].gameObject.activeSelf) continue;
                float age = (now - sparkAge[i]) / .16f;
                if (age >= 1) sparks[i].gameObject.SetActive(false);
                else sparks[i].localScale = Vector3.one * Mathf.Lerp(.4f, 1.3f, age);
            }
            foreach (var gun in blasters)
            {
                if (gun.flash.activeSelf && now >= gun.flashOff) gun.flash.SetActive(false);
                var b = gun.body;
                // Held locally (no gravity) or by a peer (kinematic): leave it alone.
                if (!b.useGravity || b.isKinematic || (b.position - gun.stand).sqrMagnitude < .04f)
                { gun.returnAt = 0; continue; }
                if (gun.returnAt == 0) gun.returnAt = now + (b.position.z > -5.9f ? 2.5f : 7f);
                if (now >= gun.returnAt || b.position.y < -1)
                {
                    b.position = gun.stand;
                    b.rotation = gun.standRotation;
                    b.linearVelocity = b.angularVelocity = Vector3.zero;
                    b.WakeUp();
                    gun.returnAt = 0;
                }
            }
        }
    }
}
