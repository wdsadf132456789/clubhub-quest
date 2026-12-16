using UnityEngine;
using Panel = ClubHub.Editor.InteriorMesh.Panel;

namespace ClubHub.Editor
{
    internal sealed partial class Room
    {
        void Bedroom()
        {
            var rug = paint.Floor(new Vector3(0,.044f,.55f));
            rug.Rect(0,0,4.25f,3.3f,0,Plum,Grape);
            for (int i=0;i<2;i++)
            {
                float w=2.025f-i*.082f, h=1.55f-i*.082f;
                Color tone=i==0 ? Peach : Gold;
                foreach(int side in new[]{-1,1})
                {
                    rug.Rect(0,h*side,2*w,.031f,.003f,tone);
                    rug.Rect(w*side,0,.031f,2*h,.003f,tone);
                }
            }
            rug.Disc(0,0,.88f,.004f,Ink);
            rug.Disc(0,0,.65f,.006f,Jade);
            rug.Ring(0,0,.81f,.024f,.008f,Mint);
            Spark(rug,.47f,.01f,Milk);
            foreach (int side in new[]{-1,1})
            {
                rug.Ring(side*1.93f,0,.94f,.18f,.008f,Peach,side==1 ? 90 : -90,180);
                rug.Ring(side*1.93f,0,.69f,.10f,.008f,Gold,side==1 ? 90 : -90,180);
                rug.Ring(side*1.93f,0,.43f,.28f,.008f,Mint,side==1 ? 90 : -90,180);
                Spark(rug.Offset(side*1.16f,1.08f,0),.128f,.006f,Mint);
                Spark(rug.Offset(side*1.16f,-1.08f,0),.128f,.006f,Mint);
            }

            var plaque = paint.Front(new Vector3(-3.47f,loft ? 3.14f : 2.78f,4.12f));
            plaque.Box(0,0,2.47f,.52f,.095f,Pine);
            plaque.Rect(0,-.214f,2.4f,.03f,.105f,Gold);
            if (loft)
            {
                foreach (var o in roots)
                    if (o.name=="SKYLINE LOFT") o.transform.position += Vector3.up*.36f;
                // A corner window and a low reading light above the alcove.
                var head = new Panel(paint,new Vector3(-4.75f,2.84f,-.21f),Vector3.forward,Vector3.up);
                Landscape(head,2.72f,1.24f,true);
                for (int i=0;i<2;i++)
                    paint.Floor(new Vector3(-2.01f-.23f*i,.216f+.21f*i,-.78f)).Rect(0,0,.037f,1.05f,0,Gold);
            }
            else
            {
                var shelf = paint.Front(new Vector3(.02f,3.04f,4.34f));
                shelf.Box(0,0,4.31f,.092f,.46f,Maple);
                Planter(new Vector3(1.69f,3.088f,4.1f),.65f);
                Books(new Vector3(-1.83f,3.087f,4.07f),7);
            }

            // Fitted bedding, seams and a contrasting folded throw.
            float bx=loft ? -3.7f : -3.45f, by=loft ? .62f : 0f, bz=loft ? -.1f : 1f;
            var trim=paint.Front(new Vector3(bx,by,bz-1.21f));
            trim.Rect(0,.48f,1.38f,.06f,0,Maple);
            trim.Box(0,.72f,1.41f,.19f,.018f,Peach);
            var blanket=paint.Floor(new Vector3(bx,by+.809f,bz-.92f));
            blanket.Rect(0,0,1.405f,.54f,0,Peach);
            blanket.Rect(0,.17f,1.405f,.056f,.004f,Milk);
            blanket.Rect(0,.086f,1.405f,.023f,.004f,Gold);
            var board=paint.Front(new Vector3(bx,by+1.23f,bz+1.055f));
            board.Rect(0,0,1.45f,.34f,0,Pine,Jade);
            board.Rect(0,.12f,1.32f,.017f,.006f,Mint);
            var desk=paint.Front(new Vector3(3.4f,.83f,1.315f));
            desk.Rect(0,0,2.16f,.12f,0,Maple,Gold);
            paint.Floor(new Vector3(3.4f,.913f,1.8f)).Rect(0,0,1.55f,.71f,0,Pine,Jade);
            var lamp=paint.Floor(new Vector3(4.01f,1.48f,1.94f));
            lamp.Disc(0,0,.19f,0,Milk);
            lamp.Ring(0,0,.201f,.028f,.003f,Gold);
            Planter(new Vector3(2.56f,.91f,2.08f),.50f);
            // Task light and a tabletop radio with twin grilles.
            var light=paint.Front(new Vector3(4.01f,1.33f,1.947f));
            light.Box(0,0,.39f,.21f,.206f,loft ? Jade : Peach);
            light.Rect(0,-.076f,.39f,.037f,.21f,Milk);
            var radio=paint.Front(new Vector3(3.21f,1.08f,2.245f));
            radio.Box(0,0,.74f,.33f,.175f,Ink);
            radio.Rect(0,0,.71f,.294f,.18f,loft ? Jade : Maple);
            foreach(int side in new[]{-1,1})
            {
                radio.Disc(.217f*side,0,.123f,.185f,Ink);
                radio.Ring(.217f*side,0,.079f,.012f,.19f,Gold);
                radio.Disc(.217f*side,0,.032f,.196f,Milk);
            }
            radio.Rect(0,.025f,.137f,.061f,.186f,Mint);
            radio.Stroke(.25f,.16f,.48f,.49f,.011f,.1f,Ink);
            Planter(new Vector3(4.27f,2.36f,3.4f),1.04f);
            Books(new Vector3(2.95f,2.36f,3.43f),5);
        }

        void Books(Vector3 at, int count)
        {
            var shelf = paint.Front(at);
            Color[] covers={Peach,Plum,Jade,Gold,Ink};
            for(int i=0;i<count;i++)
            {
                float h=.22f+(i*3%5)*.032f;
                shelf.Box(i*.086f,h*.5f,.081f,h,.17f,covers[i%covers.Length]);
                shelf.Rect(i*.086f,h-.061f,.081f,.018f,.174f,Milk);
            }
        }

        void Planter(Vector3 p, float scale)
        {
            // Faceted ceramics and folded leaves share the room mesh.
            var pot=paint.Floor(p);
            pot.Box(0,0,.34f*scale,.34f*scale,.32f*scale,Peach);
            pot.Offset(0,0,.28f*scale).Box(0,0,.38f*scale,.38f*scale,.06f*scale,Milk);
            pot.Rect(0,0,.32f*scale,.32f*scale,.343f*scale,Ink);
            for(int i=0;i<13;i++)
            {
                float angle=i*2.4f;
                Vector3 ray = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                Vector3 across=Vector3.Cross(ray,Vector3.up)*(.067f*scale);
                Vector3 start = p + Vector3.up*(.32f*scale) + ray*(.071f*scale);
                var end = start + (ray*(.32f-i*.021f) + Vector3.up*(.16f+.026f*i))*scale;
                var mid = (start+end)*.5f + Vector3.up*(.07f*scale);
                Color tip = i%2==0 ? Mint : Paint(0xB4D469);
                paint.Quad(start,mid+across,end,mid-across,Pine,tip);
                paint.Quad(start,mid-across,end,mid+across,Pine,tip*.85f);
            }
        }

        void SideRoom()
        {
            var display = paint.Front(new Vector3(-1.6f,1.55f,4.78f));
            if(lounge)
            {
                for(int i=-2;i<=2;i++)
                {
                    float x=i*1.25f;
                    display.Box(x,0,1.16f,1.27f,.1f,i%2==0?Plum:Pine);
                    display.Disc(x,0,.514f,.12f,Ink);
                    for(int j=0;j<4;j++) display.Ring(x,0,.27f+j*.059f,.012f,.125f,Grape);
                    display.Disc(x,0,.192f,.13f,i==0?Peach:i%2==0?Mint:Gold);
                    display.Disc(x,0,.038f,.134f,Ink);
                }
            }
            else
            {
                for(int i=-1;i<=1;i++)
                {
                    display.Box(i*1.6f,-.19f,1.46f,1.87f,.1f,Pine);
                    for(int j=0;j<4;j++) display.Rect(i*1.6f-.3f+j*.2f,-.975f,.13f,.043f,.11f,Gold);
                }
            }
            var wall = paint.Front(new Vector3(-2.1f,2.9f,4.81f));
            wall.Box(0,0,5.63f,1.11f,.13f,lounge ? Plum : Pine);
            wall.Rect(0,-.48f,5.4f,.039f,.139f,Gold);
            var floor = paint.Floor(new Vector3(-1.6f,.012f,1.35f));
            for(int i=-1;i<=1;i++)
            {
                float x=i*1.6f;
                floor.Disc(x,0,.78f,0,Ink);
                floor.Ring(x,0,.74f,.042f,.006f,lounge ? Mint : Gold);
                floor.Ring(x,0,.60f,.063f,.802f,lounge ? Peach : Milk);
                if (lounge)
                {
                    var seat=paint.Front(new Vector3(x-1.6f,1.02f,1.98f));
                    seat.Box(0,0,1.13f,.61f,.15f,Grape);
                    seat.Rect(0,.22f,1.11f,.025f,.158f,Peach);
                }
                else
                {
                    var target=wall.Offset(x+.5f,-1.47f,.2f);
                    target.Disc(0,0,.61f,0,Ink);
                    target.Disc(0,0,.52f,.008f,Milk);
                    target.Disc(0,0,.39f,.016f,Peach);
                    target.Disc(0,0,.26f,.024f,Milk);
                    target.Disc(0,0,.14f,.032f,Jade);
                    floor.Rect(x,-1.99f,.07f,2.1f,0,Milk);
                }
            }
            Planter(new Vector3(4.68f,0,4.13f),2.15f);
            Planter(new Vector3(-4.65f,0,4.13f),2.5f);
        }

        void ClubCenter()
        {
            foreach(var obj in roots)
            {
                if(obj.name!="Lounge cushion") continue;
                float x=obj.transform.position.x;
                var couch=new InteriorMesh.Panel(paint,new Vector3(x,1f,-4.36f),Vector3.left,Vector3.up);
                couch.Box(0,0,1.7f,.63f,.22f,Plum);
                couch.Rect(0,-.19f,1.67f,.041f,.227f,Gold);
                foreach(int side in new[]{-1,1})
                {
                    couch.Box(.74f*side,-.18f,.18f,.31f,1.23f,Pine);
                    couch.Box(.357f*side,.06f,.68f,.42f,.248f,Grape);
                }
                var back=obj.AddComponent<BoxCollider>();
                back.center=new Vector3(0,1,-.387f);
                back.size=new Vector3(1,1.3f,.155f);
                foreach(int side in new[]{-1,1})
                {
                    var arm=obj.AddComponent<BoxCollider>();
                    arm.center=new Vector3(.435f*side,.625f,-.032f);
                    arm.size=new Vector3(.106f,.646f,.866f);
                }
            }
            var counter=paint.Front(new Vector3(-5.3f,0,1.26f));
            counter.Box(0,.61f,5.02f,1.18f,.024f,Jade);
            for (int i=-11;i<=11;i++)
                counter.Box(.21f*i,.58f,.081f,1.12f,.064f,Pine);
            counter.Box(0,1.11f,5.09f,.069f,.075f,Mint);
            counter.Box(0,.095f,5.09f,.16f,.09f,Ink);
            Planter(new Vector3(-7.31f,1.37f,1.92f),1.04f);
            var welcome=paint.Front(new Vector3(-5.3f,2.5f,3.203f));
            welcome.Rect(0,0,5.66f,3.48f,0,Ink,Pine);
            welcome.Rect(0,1.64f,5.66f,.117f,.009f,Gold);
            welcome.Rect(0,-.52f,4.52f,.034f,.009f,Jade);
            foreach (int side in new[]{-1,1})
                Spark(welcome.Offset(side*1.94f,-.17f,.01f),.143f,0,Gold);
            var title = paint.Front(new Vector3(-8.3f,4.45f,11.77f));
            title.Box(0,0,8.33f,1.59f,.24f,Pine);
            title.Rect(0,-.72f,8.1f,.036f,.25f,Mint);

            // Frame each whiteboard where the scene puts it. They moved left to make room for the range portal.
            foreach(var board in roots)
            {
                if(board.name!="Whiteboard") continue;
                float x=board.transform.position.x;
                var notes=paint.Front(new Vector3(x,1.62f,10.72f));
                notes.Box(0,0,3.94f,1.76f,.09f,Maple);
                notes.Box(0,-.832f,3.83f,.062f,.36f,Gold);
                foreach(int side in new[]{-1,1})
                    notes.Box(1.6f*side,-1.2f,.086f,.86f,.08f,Pine);
            }
            var gym=paint.Floor(new Vector3(-11.15f,.01f,7.15f));
            gym.Rect(0,0,4.55f,5.4f,0,Pine,Jade);
            gym.Ring(-1.05f,.05f,1.08f,.041f,.005f,Gold);
            gym.Rect(1.18f,0,1.73f,5.15f,.004f,Ink);
            for(int i=0;i<7;i++)
                gym.Rect(1.18f,-1.8f+.6f*i,1.29f,.07f,.008f,Mint);
            for(int i=0;i<4;i++)
            {
                var spawn=paint.Floor(new Vector3(-2+2*i,.044f,-8.7f));
                spawn.Disc(0,0,.49f,0,Pine);
                Spark(spawn,.27f,.008f,Milk);
            }
            Court();
        }

        void Court()
        {
            var court=paint.Floor(new Vector3(7.1f,.033f,2f));
            court.Rect(0,0,10.5f,14.6f,0,Ink,Pine);
            foreach(int side in new[]{-1,1})
            {
                court.Rect(side*5.09f,0,.065f,14.4f,.014f,Milk);
                court.Rect(0,side*7.18f,10.25f,.065f,.014f,Milk);
                court.Rect(0,side*5.48f,3.34f,3.36f,.004f,Jade);
                court.Rect(0,side*3.80f,3.34f,.044f,.014f,Milk);
                foreach(int lane in new[]{-1,1})
                    court.Rect(lane*1.67f,side*5.48f,.044f,3.37f,.014f,Milk);
                court.Ring(0,side*3.8f,1.23f,.044f,.014f,Milk);
                court.Ring(0,side*6.08f,4.23f,.056f,.014f,Gold,side>0 ? 180 : 0,180,64);
                foreach(int lane in new[]{-1,1})
                    court.Rect(lane*4.202f,side*6.62f,.056f,1.10f,.014f,Gold);

                var board=new Panel(paint,new Vector3(7.1f,3.17f,2+side*5.986f),Vector3.right*side,Vector3.up);
                foreach(int s in new[]{-1,1})
                {
                    board.Rect(0,s*.394f,1.57f,.061f,0,Ink);
                    board.Rect(s*.759f,0,.061f,.823f,0,Ink);
                    board.Rect(0,-.069f+s*.215f,.69f,.04f,0,Peach);
                    board.Rect(s*.325f,-.069f,.04f,.46f,0,Peach);
                }
                board.Box(0,-.292f,.16f,.07f,.145f,Peach);
                // Replace the visible row of disconnected spheres with a continuous rim and net.
                // All original ball colliders remain in the scene.
                var hoop=new Vector3(7.1f,2.88f,2+side*5.66f);
                var top=paint.Floor(hoop);
                var bottom=paint.Ceiling(hoop);
                top.Ring(0,0,.354f,.064f,.023f,Peach);
                bottom.Ring(0,0,.354f,.064f,.023f,Peach);
                for(int i=0;i<48;i++)
                {
                    Vector3 Dir(float k) => Quaternion.AngleAxis(k*7.5f,Vector3.up)*Vector3.forward;
                    var a=hoop+Dir(i)*.354f;
                    var b=hoop+Dir(i+1)*.354f;
                    var rise=Vector3.up*.023f;
                    paint.Quad(a-rise,a+rise,b+rise,b-rise,Paint(0xDB5733),Peach);
                    if (i%4!=0) continue;
                    foreach(int twist in new[]{-1,1})
                    {
                        Vector3 knot=hoop+Dir(i)*.32f;
                        Vector3 end=hoop+Dir(i+twist*8)*.21f - Vector3.up*.41f;
                        var edge=Dir(i+12)*.008f;
                        paint.Quad(knot-edge,knot+edge,end+edge,end-edge,Milk,Milk);
                        paint.Quad(end-edge,end+edge,knot+edge,knot-edge,Milk,Milk);
                    }
                }
            }
            court.Rect(0,0,10.22f,.054f,.014f,Milk);
            court.Disc(0,0,1.32f,.017f,Ink);
            court.Ring(0,0,1.32f,.069f,.02f,Milk);
            court.Ring(0,0,1.10f,.13f,.02f,Peach);
            Spark(court,.775f,.026f,Gold);
        }
    }
}
