using UnityEngine;

namespace ClubHub
{
    public sealed class ClubHubArcade : MonoBehaviour
    {
        static readonly string[] Notes = {"C", "D", "E", "G", "A"};
        static readonly float[] Ratios = {1, 1.12246f, 1.25992f, 1.49831f, 1.68179f};
        TextMesh label;
        AudioSource sound;
        ClubHubPlayer player;
        ClubHubProp[] balls;
        bool[] armed;
        int pad = -1, score;
        bool music;

        void Start()
        {
            music = gameObject.scene.name == "LoungeRoom";
            transform.position = new Vector3(-2.1f,2.54f,4.59f);
            label = ClubHubSign.AddText(gameObject,.06f);
            sound = gameObject.AddComponent<AudioSource>();
            sound.clip = Resources.Load<AudioClip>("AtlasBell");
            sound.volume = .32f;
            if (music) Show("Walk on the notes");
            else
            {
                balls = FindObjectsByType<ClubHubProp>(FindObjectsSortMode.None);
                armed = new bool[balls.Length];
                Show("Throw at the rings   /   0 pts");
            }
        }

        void Show(string message)
        {
            ClubHubSign.SetFittedText(label,message,.06f,4.8f,.20f);
        }

        void Chime(int note)
        {
            if (!sound.clip) return;
            sound.pitch = Ratios[note];
            sound.Play();
        }

        void Update()
        {
            if (!music) return;
            if (!player) player = FindFirstObjectByType<ClubHubPlayer>();
            if (!player || !player.View) return;
            var p = player.View.transform.position;
            int current = -1;
            for (int i=0;i<5;i++)
            {
                float dx=p.x+1.6f-(i-2)*1.2f, dz=p.z+1.62f;
                if (dx*dx+dz*dz < .57f*.57f) current=i;
            }
            if (current==pad) return;
            pad=current;
            if (pad<0) return;
            Chime(pad);
            Show("Now playing   /   "+Notes[pad]);
        }

        void FixedUpdate()
        {
            if (balls==null) return;
            for(int i=0;i<balls.Length;i++)
            {
                if (!balls[i] || !balls[i].Body) continue;
                var body=balls[i].Body;
                var p=body.position;
                if (p.z<3.45f) armed[i]=true;
                if (!armed[i] || p.z<4.4f) continue;
                armed[i]=false;
                if (body.isKinematic || body.linearVelocity.z<.3f) continue;
                float dx=p.x-Mathf.Clamp(Mathf.Round(p.x/1.6f),-2,0)*1.6f;
                float distance=Mathf.Sqrt(dx*dx+(p.y-1.43f)*(p.y-1.43f));
                if (distance>.61f) continue;
                int points=distance<=.14f ? 5 : distance<=.39f ? 3 : 1;
                score+=points;
                Chime(points-1);
                Show("+"+points+"   /   "+score+" pts");
            }
        }
    }
}
