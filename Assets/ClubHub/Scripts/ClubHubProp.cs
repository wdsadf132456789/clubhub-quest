using UnityEngine;

namespace ClubHub
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ClubHubProp : MonoBehaviour
    {
        [SerializeField] int propId;
        Material seamMaterial;
        Vector3 origin;
        Rigidbody body;
        public int Id => propId;
        public Rigidbody Body => body;

        internal void SetRuntimeId(int id) => propId = id;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            origin = transform.position;
            if (gameObject.name == "Basketball") AddBasketballSeams();
        }

        void AddBasketballSeams()
        {
            var shader = Resources.Load<Shader>("ClubHubScenery");
            if (!shader) return;
            seamMaterial = new Material(shader);
            seamMaterial.SetColor("_BaseColor", new Color(.09f, .04f, .025f));

            const int segments = 48;
            foreach (var rotation in new[] { Quaternion.identity, Quaternion.Euler(90f, 0, 0), Quaternion.Euler(0, 90f, 0) })
            {
                var seam = new GameObject("Basketball seam");
                seam.transform.SetParent(transform, false);
                var line = seam.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.loop = true;
                line.widthMultiplier = .003f;
                line.sharedMaterial = seamMaterial;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.positionCount = segments;
                for (int i = 0; i < segments; i++)
                {
                    float angle = 2f * Mathf.PI * i / segments;
                    line.SetPosition(i, rotation * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * .505f);
                }
            }
        }

        void OnDestroy()
        {
            if (seamMaterial) Destroy(seamMaterial);
        }

        void FixedUpdate()
        {
            if (!body.isKinematic && body.position.y < -5f)
            {
                body.position = origin;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }
    }
}
