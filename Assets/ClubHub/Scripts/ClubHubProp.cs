using UnityEngine;

namespace ClubHub
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ClubHubProp : MonoBehaviour
    {
        [SerializeField] int propId;
        Vector3 origin;
        Rigidbody body;
        public int Id => propId;
        public Rigidbody Body => body;

        internal void SetRuntimeId(int id) => propId = id;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            origin = transform.position;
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
