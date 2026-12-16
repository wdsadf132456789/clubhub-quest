using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace ClubHub
{

    public sealed class ClubHubBoardwalk : MonoBehaviour
    {
        readonly List<Mesh> meshes = new();
        readonly List<Rigidbody> pins = new();
        readonly List<Vector3> rack = new();
        readonly List<Rigidbody> balls = new();
        readonly List<Vector3> stands = new();
        readonly List<Transform> fish = new();
        readonly HashSet<Rigidbody> delivered = new();
        Material finish;
        TextMesh score;
        AudioSource bell;
        bool reef;
        float resetAt;
        int previous;
        readonly TextMesh[] boards=new TextMesh[5];
        readonly int[] high=new int[5],fallen=new int[5];
        readonly float[] rerack=new float[5],returnAt=new float[5];
        readonly Color[] colors={ Pink, Amber, Aqua, new(.74f,.46f,1), new(.54f,1,.4f) };
        static readonly Color Aqua = new(.28f,.95f,.95f), Amber = new(1,.66f,.18f), Pink = new(1,.27f,.46f);

        Mesh Model(AvatarMesh builder)
        {
            var mesh = new Mesh();
            builder.Finish(mesh);
            meshes.Add(mesh);
            return mesh;
        }

        Transform Part(string title, Mesh mesh, Vector3 at)
        {
            var item = new GameObject(title);
            item.transform.SetParent(transform,false);
            item.transform.position=at;
            item.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=finish;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            return item.transform;
        }

        void Start()
        {
            reef=gameObject.scene.name=="CoralCove";
            finish=new Material(Resources.Load<Shader>("ClubHubWear"));
            if(reef)
            {
                var panel=new GameObject("Round score");
                panel.transform.SetParent(transform,false);
                panel.transform.position=new Vector3(-1.6f,2.38f,4.52f);
                score=ClubHubSign.AddText(panel,.06f);
            }
            bell=gameObject.AddComponent<AudioSource>();
            bell.clip=Resources.Load<AudioClip>("AtlasBell");
            bell.volume=.35f;
            foreach(var root in gameObject.scene.GetRootGameObjects())
            {
                if(root.name!="Toss ball" || !root.TryGetComponent<Rigidbody>(out var body)) continue;
                balls.Add(body);
                stands.Add(body.position);
                body.mass=reef ? .25f : 9f;
                var orb=new AvatarMesh();
                orb.Ball(Vector3.zero,Vector3.one*.5f,reef ? new Color(.8f,1f,1f) : colors[root.GetComponent<ClubHubProp>().Id-1],0,20,12);
                if(reef)
                {
                    orb.Dot(new(-.15f,.2f,-.41f),.081f,Color.white);
                    orb.Dot(new(.13f,-.2f,-.42f),.058f,Aqua);
                }
                else for(int i=0;i<3;i++)
                    orb.Dot(new(.12f*Mathf.Cos(i*2.094f),.12f*Mathf.Sin(i*2.094f),-.47f),.048f,Color.black);
                root.GetComponent<MeshFilter>().sharedMesh=Model(orb);
                root.GetComponent<MeshRenderer>().sharedMaterial=finish;
            }
            if(reef) Aquarium(); else Bowling();
            if(reef) Status(0);
        }

        void Bowling()
        {
            var pin=new AvatarMesh();
            pin.Band(new(0,.075f,0),.15f,.095f,.095f,Color.white,1.22f);
            pin.Ball(new(0,.18f,0),new(.12f,.16f,.12f),Color.white);
            pin.Band(new(0,.33f,0),.19f,.079f,.079f,Color.white,.68f);
            pin.Band(new(0,.347f,0),.035f,.073f,.073f,Pink);
            pin.Band(new(0,.399f,0),.02f,.066f,.066f,Pink);
            pin.Dot(new(0,.47f,0),.083f,Color.white);
            var mesh=Model(pin);
            for(int lane=0;lane<5;lane++)
            {
                float x=(lane-2)*4;
                var panel=new GameObject("Lane "+(lane+1));
                panel.transform.SetParent(transform,false);
                panel.transform.position=new Vector3(x,2.52f,6.92f);
                boards[lane]=ClubHubSign.AddText(panel,.1f);
                boards[lane].color=colors[lane];
                Board(lane);
            for(int row=0;row<4;row++)
            for(int i=0;i<=row;i++)
            {
                var place=new Vector3(x+(i-row*.5f)*.41f,.006f,4.55f+row*.36f);
                var item=Part("Pin",mesh,place).gameObject;
                var baseBox=item.AddComponent<BoxCollider>();
                baseBox.size=new(.18f,.28f,.18f);
                baseBox.center=Vector3.up*.14f;
                var neck=item.AddComponent<CapsuleCollider>();
                neck.center=Vector3.up*.388f;
                neck.radius=.071f;
                neck.height=.32f;
                var body=item.AddComponent<Rigidbody>();
                body.mass=.5f;
                pins.Add(body);
                rack.Add(place);
            }
            }
        }

        void Aquarium()
        {
            for(int j=0;j<3;j++)
            {
                var f=new AvatarMesh();
                Color c=j==0 ? Amber : j==1 ? Aqua : Pink;
                f.Ball(Vector3.zero,new(.28f,.156f,.088f),c);
                foreach(int s in new[]{-1,1})
                {
                    f.Ball(new(-.279f,.065f*s,0),new(.126f,.065f,.04f),c,-s*36);
                    f.Dot(new(.161f,.024f,.069f*s),.036f,Color.white);
                    f.Dot(new(.171f,.028f,.093f*s),.019f,Color.black);
                }
                f.Ball(new(-.077f,0,0),new(.048f,.157f,.091f),Color.white);
                var mesh=Model(f);
                for(int i=0;i<3;i++) fish.Add(Part("Reef fish",mesh,Vector3.zero));
            }
            Swim(0);
        }

        void Swim(float t)
        {
            for(int i=0;i<fish.Count;i++)
            {
                float a=t*(.22f+i*.009f)+i*2.4f;
                var item=fish[i];
                item.localPosition=new(4.44f*Mathf.Sin(a),2.95f+.37f*Mathf.Sin(3*a+i),3.72f*Mathf.Cos(a));
                item.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,8*Mathf.Sin(8*a));
            }
        }

        void Status(int count)
        {
            string message=count==3 ? "Reef restored!" : $"Bring pearls to the gold ring   {count} / 3";
            ClubHubSign.SetFittedText(score,message,.065f,4.9f,.29f);
            if(count>0 && Application.isPlaying) { bell.pitch=1+.06f*count; bell.Play(); }
            previous=count;
        }

        void Update()
        {
            if(!reef) { Lanes(); return; }
            Swim(Time.time);
            if(resetAt>0 && Time.time>=resetAt)
            {
                // Leave held balls alone until the player releases them.
                foreach(var b in balls) if(!b.useGravity || b.isKinematic) return;

                for(int i=0;i<balls.Count;i++) ResetBody(balls[i],stands[i]);
                delivered.Clear();
                resetAt=0;
                    Status(0);
                return;
            }
            if(reef)
            {
                foreach(var ball in balls)
                {
                    var p=ball.position-new Vector3(-1.3f,0,2.25f);
                    if(ball.useGravity && p.y<.45f && p.x*p.x+p.z*p.z<.81f) delivered.Add(ball);
                }
                if(previous!=delivered.Count) Status(delivered.Count);
                if(previous==3 && resetAt==0) resetAt=Time.time+4;
            }
        }

        internal int[] Best => high;
        internal void Merge(int[] values)
        {
            if(reef || values==null || values.Length!=5) return;
            for(int i=0;i<5;i++)
                if(boards[i] && values[i]>high[i] && values[i]<=10)
                {
                    high[i]=values[i];
                    Board(i);
                }
        }

        void Board(int lane)
        {
            string value=fallen[lane]==10 ? "ALL DOWN" : fallen[lane]+" / 10";
            ClubHubSign.SetFittedText(boards[lane],$"LANE 0{lane+1}     BEST {high[lane]}\n{value}",.13f,3.04f,1.03f);
        }

        void Lanes()
        {
            for(int lane=0;lane<5;lane++)
            {
                int down=0;
                for(int i=lane*10;i<lane*10+10;i++)
                    if(pins[i].transform.up.y<.65f || pins[i].position.y< -1) down++;
                if(down>fallen[lane])
                {
                    fallen[lane]=down;
                    high[lane]=Mathf.Max(high[lane],down);
                    rerack[lane]=Time.time+5;
                    bell.pitch=1+.06f*down;
                    bell.Play();
                    Board(lane);
                }
                if(rerack[lane]>0 && Time.time>=rerack[lane])
                {
                    for(int i=lane*10;i<lane*10+10;i++) ResetBody(pins[i],rack[i]);
                    rerack[lane]=0;
                    fallen[lane]=0;
                    Board(lane);
                }
            }
            for(int i=0;i<balls.Count;i++)
            {
                var b=balls[i];
                if(!b.useGravity || b.isKinematic || (b.position-stands[i]).sqrMagnitude<.16f)
                { returnAt[i]=0; continue; }
                if(returnAt[i]==0) returnAt[i]=Time.time+9;
                if(b.position.z>6.7f || Time.time>=returnAt[i])
                {
                    ResetBody(b,stands[i]);
                    returnAt[i]=0;
                }
            }
        }

        static void ResetBody(Rigidbody body,Vector3 place)
        {
            body.position=place;
            body.rotation=Quaternion.identity;
            body.linearVelocity=body.angularVelocity=Vector3.zero;
            body.WakeUp();
        }

        void OnDestroy()
        {
            if(!Application.isPlaying) return;
            foreach(var mesh in meshes) Destroy(mesh);
            if(finish) Destroy(finish);
        }
    }
}
