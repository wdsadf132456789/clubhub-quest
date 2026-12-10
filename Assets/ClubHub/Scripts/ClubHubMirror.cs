using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ClubHub
{
    internal sealed class ClubHubMirror : MonoBehaviour
    {
        Camera viewer, reflection;
        RenderTexture image;
        Material material;
        Mesh mesh;
        Renderer face;
        float nextUpdate;

        public void Initialize(Camera source)
        {
            var template = Resources.Load<Material>("ClubHubMirror");
            if (!template) return;
            viewer = source;
            image = new RenderTexture(192, 288, 24) { name = "DormRoom mirror" };
            material = new Material(template) { mainTexture = image };

            var surface = new GameObject("Live mirror surface");
            surface.transform.SetParent(transform, false);
            surface.transform.localPosition = Vector3.back * .54f;
            mesh = new Mesh { name = "Mirror face" };
            mesh.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0),
                new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) };
            mesh.uv = new[] { Vector2.right, Vector2.zero, Vector2.up, Vector2.one };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            face = surface.AddComponent<MeshRenderer>();
            face.sharedMaterial = material;
            face.shadowCastingMode = ShadowCastingMode.Off;
            face.enabled = false;

            reflection = new GameObject("DormRoom reflection camera").AddComponent<Camera>();
            reflection.enabled = false;
            reflection.stereoTargetEye = StereoTargetEyeMask.None;
            reflection.allowMSAA = false;
            reflection.allowHDR = false;
            reflection.clearFlags = CameraClearFlags.SolidColor;
            reflection.backgroundColor = viewer.backgroundColor;
            var data = reflection.GetUniversalAdditionalCameraData();
            data.renderShadows = false;
            data.renderPostProcessing = false;
        }

        void LateUpdate()
        {
            if (!reflection || !viewer || Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + .125f;
            Vector3 center = face.transform.position;
            Vector3 normal = -transform.forward;
            Vector3 offset = viewer.transform.position - center;
            float depth = Vector3.Dot(offset, normal);
            if (depth < .12f || offset.sqrMagnitude > 25f ||
                Vector3.Dot(viewer.transform.forward, -offset.normalized) < .55f) return;

            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = image };
            if (!RenderPipeline.SupportsRenderRequest(reflection, request)) return;
            reflection.transform.SetPositionAndRotation(viewer.transform.position - 2f * depth * normal,
                Quaternion.LookRotation(normal, transform.up));
            Vector3 localCenter = reflection.transform.InverseTransformPoint(center);
            float near = depth + .02f;
            float scale = near / depth;
            float halfWidth = transform.TransformVector(Vector3.right).magnitude * .5f;
            float halfHeight = transform.TransformVector(Vector3.up).magnitude * .5f;
            reflection.nearClipPlane = near;
            reflection.farClipPlane = 18f;
            reflection.projectionMatrix = Matrix4x4.Frustum(
                (localCenter.x - halfWidth) * scale, (localCenter.x + halfWidth) * scale,
                (localCenter.y - halfHeight) * scale, (localCenter.y + halfHeight) * scale, near, 18f);
            face.enabled = false;
            try
            {
                RenderPipeline.SubmitRenderRequest(reflection, request);
                face.enabled = true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("DormRoom reflection is unavailable: " + exception.Message, this);
                enabled = false;
            }
        }

        void OnDestroy()
        {
            if (reflection) Destroy(reflection.gameObject);
            if (image) Destroy(image);
            if (material) Destroy(material);
            if (mesh) Destroy(mesh);
        }
    }
}
