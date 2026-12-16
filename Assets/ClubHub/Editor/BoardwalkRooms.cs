using UnityEngine;
using UnityEngine.SceneManagement;
using Panel = ClubHub.Editor.InteriorMesh.Panel;

namespace ClubHub.Editor
{
    internal sealed partial class Room
    {
        bool Alley => scene.name=="NeonLanes";
        bool Reef => scene.name=="CoralCove";
        Color LaneColor(int i) => i switch {
            0=>Paint(0xff4575),1=>Gold,2=>Mint,3=>Paint(0xb982ff),_=>Paint(0xb6ff58)
        };

        void Boardwalk()
        {
            var game=new GameObject(scene.name+" activity");
            SceneManager.MoveGameObjectToScene(game,scene);
            game.AddComponent<ClubHubBoardwalk>();
            var floor=paint.Floor(new Vector3(0,.01f,0));
            if(Reef)
            {
                var sign=paint.Front(new Vector3(-1.6f,2.68f,4.78f));
                sign.Box(0,0,5.6f,1.3f,.14f,Ink);
                sign.Rect(0,-.55f,5.4f,.04f,.16f,Mint);
                floor.Disc(-1.3f,2.25f,1.1f,0,Pine);
                floor.Ring(-1.3f,2.25f,1.06f,.15f,.006f,Gold);
                Spark(floor.Offset(-1.3f,2.25f,.01f),.61f,0,Milk);
                foreach(var root in roots)
                {
                    if(root.name!="Pearl stand") continue;
                    var p=root.transform.position;
                    floor.Ring(p.x,p.z,.8f,.05f,0,Mint);
                    floor.Ring(p.x,p.z,.61f,.07f,.8f,Gold);
                    for(int i=1;i<=5;i++)
                    {
                        var v=Vector3.Lerp(p,new Vector3(-1.3f,0,2.25f),i/7f);
                        floor.Disc(v.x,v.z,.055f,.004f,Milk,10);
                    }
                }
                for(int i=0;i<6;i++) paint.Ceiling(new Vector3(0,3.8f,0)).Ring(0,0,.7f+i*.65f,.04f,0,i%2==0?Jade:Mint);
                return;
            }
            var kiosk=paint.Front(new Vector3(9.7f,1.43f,-4.22f));
            kiosk.Box(0,0,2.06f,2.86f,.12f,Ink);
            kiosk.Box(0,1.38f,2.08f,.1f,.14f,Mint);
            var barrier=game.AddComponent<BoxCollider>();
            barrier.center=new Vector3(9.7f,1.43f,-4.28f);
            barrier.size=new Vector3(2.06f,2.86f,.12f);
            var fascia=paint.Front(new Vector3(0,2.5f,7.17f));
            fascia.Box(0,.98f,4.1f,.43f,.2f,Ink);
            var lights=paint.Ceiling(new Vector3(0,3.74f,0));
            floor.Rect(0,2.6f,20,12,.003f,Ink);
            for(int i=0;i<5;i++)
            {
                float x=(i-2)*4;
                Color tint=LaneColor(i);
                fascia.Box(x,0,3.83f,1.57f,.17f,Ink);
                fascia.Rect(x,0,3.64f,1.37f,.18f,Plum,Ink);
                fascia.Rect(x,-.71f,3.66f,.057f,.2f,tint);
                floor.Rect(x,1.85f,3.14f,10.4f,.007f,Maple,Paint(0xffdc9f));
                for(int j=-7;j<=7;j++) floor.Rect(x+j*.204f,1.85f,.009f,10.4f,.009f,Paint(0xb47c5b));
                floor.Rect(x,-3.24f,3.15f,.13f,.012f,tint);
                for(int j=-3;j<=3;j++)
                {
                    float a=x+.35f*j, z=-1.24f-.18f*Mathf.Abs(j);
                    foreach(int side in new[]{-1,1}) floor.Stroke(a,z,a+side*.07f,z-.15f,.044f,.017f,Ink);
                }
                foreach(int side in new[]{-1,1})
                {
                    lights.Box(x+side*1.52f,0,.14f,18,.06f,Ink);
                    lights.Rect(x+side*1.52f,0,.073f,18,.068f,tint);
                    fascia.Box(x+side*1.4f,.97f,.056f,.94f,.065f,Ink);
                    floor.Rect(x+side*1.66f,1.85f,.06f,10.4f,.011f,tint);
                }
                var stand=paint.Front(new Vector3(x-1.48f,.4f,-5.385f));
                stand.Box(0,0,.72f,.42f,.035f,Ink);
                for(int dot=0;dot<=i;dot++) stand.Disc((dot-i*.5f)*.12f,0,.043f,.041f,tint,10);
                floor.Ring(x-1.48f,-4.75f,.61f,.08f,.8f,tint);
                floor.Ring(x,-5.7f,.76f,.06f,.012f,tint);
                Spark(floor.Offset(x,-5.7f,.02f),.46f,0,tint);
            }
            for(int i=0;i<=5;i++)
            {
                float x=-10+i*4;
                floor.Box(x,2,.29f,10.8f,.22f,Plum);
                floor.Rect(x,2,.1f,10.8f,.23f,Milk);
                var rail=game.AddComponent<BoxCollider>();
                rail.center=new Vector3(x,.12f,2);
                rail.size=new Vector3(.29f,.24f,10.8f);
            }
        }

        void Lagoon(Panel glass,float w)
        {
            glass.Rect(0,2.2f,w,2.57f,.019f,Jade,Paint(0x102957));
            for(int i=0;i<24;i++)
            {
                float x=(i-11.5f)*w/24;
                float h=.25f+.57f*Mathf.Abs(Mathf.Sin(i*2.7f));
                Color tint=i%4==1?Peach:i%2==0?Mint:Pine;
                glass.Stroke(x,.96f,x+.06f,1+h,.063f,.048f,tint);
                for(int j=0;j<3;j++)
                {
                    int s=j%2==0?1:-1;
                    float y=1+j*h*.26f;
                    glass.Stroke(x+.03f,y,x+s*.14f,y+.17f,.047f,.05f,tint);
                    glass.Disc(x+s*.14f,y+.17f,.046f,.06f,tint,10);
                }
                glass.Ring(x,1.96f+.93f*Mathf.Sin(i*1.6f),.07f+h*.045f,.012f,.064f,Mint,0,360,14);
                if(i%6==0) glass.Box(x,2.2f,.09f,2.58f,.103f,Ink);
            }
        }
    }
}
