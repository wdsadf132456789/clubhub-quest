using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClubHub.Editor
{
    internal sealed partial class Room
    {
        bool Range => scene.name=="ShootingRange";

        void ShootingRange()
        {
            var game=new GameObject(scene.name+" activity");
            SceneManager.MoveGameObjectToScene(game,scene);
            game.AddComponent<ClubHubRange>();
            Color orange=Paint(0xffa53d), steel=Paint(0x6E7890), hot=Paint(0xff5a3c);

            // Freestanding Club Center door: cover its back and stop players walking through it.
            foreach(var root in roots)
            {
                if(root.name!="CLUB CENTER" || !root.TryGetComponent<ClubHubInteractable>(out _)) continue;
                var p=root.transform.position;
                var kiosk=paint.Front(new Vector3(p.x,1.43f,p.z+.28f));
                kiosk.Box(0,0,2.06f,2.86f,.12f,Ink);
                kiosk.Box(0,1.38f,2.08f,.1f,.14f,orange);
                var barrier=game.AddComponent<BoxCollider>();
                barrier.center=new Vector3(p.x,1.43f,p.z+.22f);
                barrier.size=new Vector3(2.06f,2.86f,.12f);
            }

            var floor=paint.Floor(new Vector3(0,.01f,0));
            floor.Rect(0,-6.02f,12.6f,.1f,.004f,hot);
            foreach(float x in new[]{-5.25f,-1.75f,1.75f,5.25f})
                floor.Rect(x,2.6f,.06f,17,.004f,orange);
            foreach(float lane in new[]{-3.5f,0f,3.5f})
            {
                foreach(float z in new[]{.5f,4.8f,10.2f})
                    floor.Rect(lane,z,2.6f,.04f,.003f,Milk);
                floor.Rect(lane,4.8f,2.3f,.12f,.005f,Ink);
            }
            foreach(float z in new[]{7.4f,8.6f}) floor.Rect(0,z,10.4f,.1f,.005f,Ink);
            floor.Ring(5.75f,-4.7f,.42f,.06f,.006f,orange);
            Spark(floor.Offset(-5.2f,-10.6f,.006f),.3f,0,orange);

            // Firing counter fronts and blaster mats.
            foreach(var root in roots)
            {
                if(root.name!="Blaster stand") continue;
                var p=root.transform.position;
                var s=root.transform.localScale;
                var front=paint.Front(new Vector3(p.x,0,p.z-s.z*.5f-.004f));
                front.Box(0,s.y*.5f,s.x+.02f,s.y,.02f,Ink);
                front.Rect(0,s.y-.08f,s.x,.05f,.025f,orange);
                front.Rect(0,.08f,s.x,.03f,.025f,steel);
                var top=paint.Floor(new Vector3(p.x,s.y+.004f,p.z));
                top.Rect(0,0,s.x,s.z,0,steel);
                top.Rect(0,-.05f,.55f,.34f,.002f,Pine);
            }

            // Backstop and hanging scoreboard.
            var berm=paint.Front(new Vector3(0,0,length*.5f-.01f));
            berm.Rect(0,1.9f,width-.1f,3.7f,.01f,Ink,Plum);
            for(int i=0;i<4;i++) berm.Box(0,.45f+i*.85f,width-.2f,.08f,.12f,i%2==0?orange:steel);
            var sign=paint.Front(new Vector3(0,2.98f,-2.9f));
            sign.Box(0,0,6.3f,1.2f,.05f,Ink);
            sign.Rect(0,-.57f,6.2f,.04f,.055f,orange);
            sign.Rect(0,.57f,6.2f,.04f,.055f,orange);
            foreach(int side in new[]{-1,1}) sign.Box(side*2.9f,.8f,.04f,.42f,.04f,steel);
            var lights=paint.Ceiling(new Vector3(0,3.98f,0));
            foreach(float x in new[]{-3.5f,0f,3.5f}) lights.Rect(x,2.6f,.12f,17,.005f,Milk);
        }
    }
}
