using UnityEngine;
using UnityEngine.SceneManagement;
using Panel = ClubHub.Editor.InteriorMesh.Panel;

namespace ClubHub.Editor
{
    internal sealed partial class Room
    {
        Color Theme => Range ? Paint(0xE8892B) : Reef ? Mint : Alley ? Grape : dorm ? Paint(0xB74C39) : loft ? Paint(0x276997) :
            lounge ? Paint(0x603785) : center ? Paint(0x08767C) : Paint(0xD94B28);

        // Panoramic bays are drawn into the same mesh as the architecture.
        void Panorama(Panel p, float w, float h, bool evening)
        {
            if (dorm || loft) Landscape(p,w,h,dorm);
            else
            {
                p.Box(0,0,w+.18f,h+.18f,.06f,Ink);
                p.Rect(0,0,w,h,.066f,lounge ? Peach : Gold,lounge ? Plum : Theme);
                p.Disc(w*.24f,h*.18f,h*.22f,.07f,Milk);
                for(int i=0;i<24;i++)
                {
                    float x=w*((i+.5f)/24-.5f);
                    float rise=h*(.24f+.32f*Mathf.PerlinNoise(i*.63f,evening ? 6 : 1));
                    p.Rect(x,(rise-h)/2,w/24+.002f,rise,.08f,Ink,lounge ? Grape : Pine);
                    for(int j=1;j<5;j++)
                        if ((i+j)%3!=0 && j*.09f*h<rise-.06f)
                            p.Rect(x,h*(j*.09f-.5f),w*.018f,.035f,.09f,i%2==0 ? Mint : Gold);
                }
                if(lounge)
                    for(int i=-11;i<=11;i++)
                        p.Rect(i*w/25,-h*.34f,.07f,.13f+.27f*Mathf.Abs(Mathf.Cos(i*.72f)),.112f,Peach,Mint);
            }
            for(int i=-1;i<=1;i++) p.Box(i*w*.25f,0,.052f,h,.13f,Ink);
            p.Box(0,-h*.5f,w+.24f,.095f,.23f,Maple);
            p.Box(0,h*.5f,w+.2f,.11f,.17f,Theme);
            if(dorm)
                foreach(int side in new[]{-1,1})
                    for(int i=0;i<4;i++)
                        p.Box(side*(w*.5f-.092f*i),-.085f,.096f,h+.21f,.19f+.025f*(i%2),i%2==0 ? Peach : Theme);
        }

        void Atlas()
        {
            var ceiling=paint.Ceiling(new Vector3(0,height-.21f,0));
            if(center)
            {
                // Suspended ribbon canopy over the arrivals concourse.
                for(int i=0;i<9;i++)
                {
                    float z=-9+i*1.35f;
                    var fin=paint.Front(new Vector3(-2.2f,5.25f+.36f*Mathf.Cos(i*.8f),z));
                    fin.Box(0,0,6.6f,.37f,.21f,i%2==0 ? Theme : Ink);
                    fin.Box(0,-.16f,6.62f,.044f,.225f,i%3==0 ? Gold : Mint);
                    foreach(int s in new[]{-1,1}) fin.Box(3*s,.49f,.043f,.85f,.04f,Ink);
                }
                var plaza=paint.Floor(new Vector3(-2, .024f,-4));
                for(int i=0;i<3;i++) plaza.Ring(0,0,2.1f-i*.18f,.103f,0,i==1 ? Milk : Theme);
                Spark(plaza,1.35f,.004f,Theme);
                for(int i=0;i<5;i++)
                {
                    float x=.35f+2.85f*i;
                    Color c=i==0 ? Mint : i==1 ? Peach : i==3 ? Paint(0xff619b) : i==4 ? Paint(0x57ddff) : Paint(0xBF99FF);
                    var banner=paint.Front(new Vector3(x,4.14f,11.51f));
                    banner.Box(0,0,2.19f,2.42f,.17f,Ink);
                    banner.Rect(0,0,2.02f,2.25f,.18f,Theme,Ink);
                    banner.Ring(0,0,.71f,.055f,.19f,c);
                    if(i==0) Spark(banner,.52f,.20f,c);
                    if(i==1) for(int j=1;j<4;j++) banner.Ring(0,0,j*.16f,.075f,.2f,c);
                    if(i==3)
                    {
                        banner.Disc(0,0,.45f,.2f,c);
                        for(int j=0;j<3;j++) banner.Disc(.16f*Mathf.Cos(j*2.094f),.16f*Mathf.Sin(j*2.094f),.07f,.21f,Ink);
                    }
                    if(i==4)
                    {
                        banner.Disc(-.1f,0,.29f,.2f,c);
                        banner.Disc(.22f,.24f,.13f,.2f,c);
                        banner.Ring(.25f,-.28f,.14f,.03f,.2f,c);
                    }
                    if(i==2) for(int j=-2;j<=2;j++) banner.Rect(j*.19f,0,.1f,1f-.33f*Mathf.Abs(j),.2f,c);
                    for(int j=0;j<4;j++) paint.Floor(new Vector3(x,.022f,10.7f-.35f*j)).Rect(0,0,1.41f,.12f,0,c);
                }
                return;
            }
            if(dorm || loft)
            {
                // Pendant garland in the bedroom, orbital mobile above the loft.
                if(loft)
                {
                    for(int i=0;i<4;i++)
                    {
                        float r=.56f+.43f*i;
                        ceiling.Ring(0,-1,r,.044f,.25f+i*.14f,i%2==0 ? Gold : Mint);
                        float x=r*Mathf.Cos(i*2.35f),z=1+r*Mathf.Sin(i*2.35f);
                        var planet=paint.Front(new Vector3(x,4.31f+.17f*i,z));
                        planet.Box(0,.64f,.018f,1.28f,.02f,Ink);
                        planet.Disc(0,0,.22f+i*.033f,.03f,i%2==0 ? Peach : Jade);
                        planet.Ring(0,0,.37f+i*.033f,.024f,.05f,Milk);
                    }
                }
                else
                {
                    for(int i=0;i<18;i++)
                    {
                        float Drop(int k)=>-.42f*Mathf.Abs(Mathf.Sin(k*Mathf.PI/9));
                        var line=paint.Front(new Vector3((i-9)*.49f,3.54f,2.68f));
                        line.Stroke(0,Drop(i),.49f,Drop(i+1),.019f,0,Ink);
                        line.Disc(0,Drop(i)-.065f,.079f,.01f,i%3==0 ? Mint : Gold,12);
                        line.Disc(0,Drop(i)-.065f,.048f,.02f,Milk,12);
                    }
                }
                var mat=paint.Floor(new Vector3(0,.069f,.55f));
                mat.Disc(0,0,.88f,0,Theme);
                for(int i=0;i<12;i++)
                {
                    float a=i*Mathf.PI/6;
                    mat.Disc(.74f*Mathf.Cos(a),.74f*Mathf.Sin(a),.04f,.003f,Milk,10);
                }
                if(loft) {mat.Disc(0,0,.52f,.005f,Milk);mat.Disc(.18f,.09f,.47f,.009f,Theme);}
                else Spark(mat,.61f,.005f,Gold);
                return;
            }
            var stage=paint.Floor(new Vector3(-1.6f,.025f,-1.62f));
            var activity=new GameObject(lounge ? "Chord walk" : "Precision toss");
            SceneManager.MoveGameObjectToScene(activity,scene);
            activity.AddComponent<ClubHubArcade>();
            if(lounge)
            {
                for(int i=-2;i<=2;i++)
                {
                    var note=stage.Offset(i*1.2f,0,0);
                    note.Disc(0,0,.57f,0,Ink);
                    note.Ring(0,0,.52f,.09f,.004f,Color.Lerp(Peach,Mint,(i+2)/4f));
                    note.Disc(-.07f,-.1f,.12f,.006f,Milk);
                    note.Rect(.026f,.06f,.045f,.35f,.008f,Milk);
                    note.Stroke(.02f,.22f,.16f,.17f,.057f,.01f,Milk);
                }
                for(int i=0;i<5;i++) ceiling.Ring(-1.6f,1.62f,.6f+i*.52f,.08f,.04f*i,i%2==0 ? Peach : Mint);
            }
            else
            {
                stage.Rect(0,0,5.1f,.13f,0,Theme);
                for(int i=-1;i<=1;i++)
                {
                    for(int j=0;j<6;j++)
                    {
                        var arrow=stage.Offset(i*1.6f,.4f+j*.36f,.006f);
                        foreach(int s in new[]{-1,1}) arrow.Stroke(0,.09f,.28f*s,-.056f,.053f,0,Theme);
                    }
                    ceiling.Box(i*1.6f-1.6f,-.74f,.25f,7,.13f,Ink);
                    ceiling.Rect(i*1.6f-1.6f,-.74f,.12f,6.9f,.14f,Peach);
                }
            }
        }
    }
}
