using UnityEngine;
using UnityEngine.Rendering;

namespace ClubHub
{
    // One shape definition for the player, wardrobe preview, mannequin and room guests.
    public sealed class ClubHubLocalAvatar : MonoBehaviour
    {
        static readonly AvatarMesh Builder = new();
        static Material material;
        Mesh head, body, voiceMouth;
        Transform headPose, bodyPose, mouthPose;
        MeshRenderer mouthRenderer;
        float mouthLevel;
        public AvatarLook Look { get; private set; }

        public void Initialize(AvatarLook look, bool firstPerson = false)
        {
            if (!material)
                material = new Material(Resources.Load<Shader>("ClubHubWear")) { name = "ClubHub wardrobe" };
            body = Part("Torso", out bodyPose);
            bodyPose.localPosition = Vector3.down * .47f;
            // Keep the entire head and all headwear out of the wearer's near plane.
            if (!firstPerson) head = Part("Head", out headPose);
            Rebuild(look);
            if (head) CreateVoiceMouth();
        }

        void CreateVoiceMouth()
        {
            var obj = new GameObject("Voice mouth");
            mouthPose = obj.transform;
            mouthPose.SetParent(headPose, false);
            var mesh = new Mesh { name = "Avatar voice mouth" };
            var builder = new AvatarMesh();
            builder.Ball(Vector3.zero, new Vector3(.036f, .032f, .012f), new Color32(0x17, 0x19, 0x2b, 255), 0, 14, 8);
            builder.Finish(mesh);
            voiceMouth = mesh;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            mouthRenderer = obj.AddComponent<MeshRenderer>();
            mouthRenderer.sharedMaterial = material;
            mouthRenderer.shadowCastingMode = ShadowCastingMode.Off;
            mouthRenderer.receiveShadows = false;
            mouthRenderer.lightProbeUsage = LightProbeUsage.Off;
            mouthRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mouthPose.localPosition = new Vector3(0, -.048f, .144f);
            mouthRenderer.enabled = false;
        }

        public void SetSpeaking(float level)
        {
            if (!mouthRenderer || !mouthPose) return;
            mouthLevel = Mathf.Lerp(mouthLevel, Mathf.Clamp01(level), 1 - Mathf.Exp(-24f * Time.deltaTime));
            bool speaking = mouthLevel > .03f;
            if (mouthRenderer.enabled != speaking) mouthRenderer.enabled = speaking;
            if (!speaking) return;
            float open = Mathf.Lerp(.18f, 1f, Mathf.Clamp01(mouthLevel * .9f + .1f));
            open *= .88f + .12f * Mathf.Sin(Time.time * 24f);
            mouthPose.localScale = new Vector3(Mathf.Lerp(.85f, 1.12f, Mathf.Clamp01(mouthLevel)), open, 1f);
        }

        public void Equip(AvatarLook look)
        {
            if (look.Bits != Look.Bits) Rebuild(look);
        }

        void Rebuild(AvatarLook look)
        {
            Look = look;
            AvatarArt.Body(Builder, look);
            Builder.Finish(body);
            if (!head) return;
            AvatarArt.Head(Builder, look);
            Builder.Finish(head);
        }

        Mesh Part(string part, out Transform pose)
        {
            var obj = new GameObject(part);
            pose = obj.transform;
            pose.SetParent(transform, false);
            var mesh = new Mesh { name = "Avatar " + part };
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mesh;
        }

        public void Follow(Transform eyes)
        {
            if (headPose) headPose.SetPositionAndRotation(eyes.position, eyes.rotation);
            Vector3 forward = Vector3.ProjectOnPlane(eyes.forward, Vector3.up);
            if (forward.sqrMagnitude > .02f) bodyPose.rotation = Quaternion.LookRotation(forward);
            bodyPose.position = eyes.position - Vector3.up * .48f - bodyPose.forward * .075f;
        }

        void OnDestroy()
        {
            Release(head);
            Release(body);
            Release(voiceMouth);
        }

        static void Release(Mesh mesh)
        {
            if (!mesh) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }
    }
}
