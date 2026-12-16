using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Panel = ClubHub.Editor.InteriorMesh.Panel;

namespace ClubHub.Editor
{
    // Work on Unity's temporary scene copy. Keep the physics, interaction components
    // and source scenes intact, with no runtime generator or second camera.
    public sealed class ClubHubInteriorBake : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if ((report?.summary.platform ?? EditorUserBuildSettings.activeBuildTarget) == BuildTarget.Android)
                Decorate(scene);
        }

        public static void Decorate(Scene scene)
        {
            if (string.IsNullOrEmpty(scene.path) || !scene.path.StartsWith("Assets/ClubHub/Scenes/")) return;
            if (scene.GetRootGameObjects().Any(o => o.name == "ClubHub room finishes")) return;
            if (scene.name is "DormRoom" or "LoftDorm" or "ClubCenter" or "LoungeRoom" or "PracticeRoom" or "NeonLanes" or "CoralCove" or "ShootingRange")
                new Room(scene).Build();
        }
    }

    internal sealed partial class Room
    {
        static Color Paint(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static readonly Color Ink=Paint(0x1C324B), Pine=Paint(0x165866), Jade=Paint(0x208E91),
            Mint=Paint(0x79E4CE), Peach=Paint(0xFF8A61), Gold=Paint(0xFFC65E), Milk=Paint(0xFFF7E3),
            Maple=Paint(0xC58051), Grape=Paint(0x635789), Plum=Paint(0x403A68);

        readonly GameObject[] roots;
        readonly Scene scene;
        readonly InteriorMesh paint = new();
        readonly InteriorMesh timber = new();
        readonly bool center, loft, dorm, lounge;
        readonly float width, length, height;
        readonly Color accent;

        internal Room(Scene scene)
        {
            this.scene = scene;
            roots = scene.GetRootGameObjects();
            center = scene.name == "ClubCenter";
            loft = scene.name == "LoftDorm";
            dorm = scene.name == "DormRoom";
            lounge = scene.name == "LoungeRoom";
            var size = roots.First(o=>o.name=="Walkable Floor").transform.localScale;
            width = size.x - .3f;
            length = size.z - .3f;
            height = roots.First(o=>o.name=="Side wall").transform.localScale.y;
            accent = Theme;
        }

        internal void Build()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/ClubHub/Materials/BakedInterior.shader");
            var boards = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ClubHub/Materials/MapleBoards.png");
            if (!shader || !boards) throw new BuildFailedException("Missing ClubHub interior shader or floor texture.");
            if (dorm) SeparateDoors();
            var contacts = new List<Bounds>();
            foreach (var obj in roots)
            {
                if (obj.TryGetComponent(out Light key))
                {
                    key.intensity = .94f;
                    key.color = new Color(1f,.953f,.9f);
                }
                if (!obj.TryGetComponent(out MeshRenderer renderer)) continue;
                switch (obj.name)
                {
                    case "Side wall":
                    case "End wall":
                        Wall(obj.transform);
                        // The loft replaces its end wall with a working window on scene load.
                        if (!loft || obj.name != "End wall" || obj.transform.position.z < 0)
                            renderer.enabled = false;
                        break;
                    case "Walkable Floor":
                    case "Woven rug":
                    case "Rug stripe":
                    case "Court line":
                    case "Court sideline":
                    case "Court surface":
                    case "Rim":
                    case "Wall tile":
                        renderer.enabled = false;
                        break;
                    case "Ceiling":
                    case "Roof east":
                    case "Roof west":
                    case "Skylight sky":
                        Roof(obj.transform, obj.name=="Skylight sky");
                        renderer.enabled = false;
                        break;
                    case "Side skirting":
                    case "End skirting":
                        break;
                    default:
                        if (renderer.bounds.min.y < .12f && !obj.TryGetComponent<Rigidbody>(out _))
                            contacts.Add(renderer.bounds);
                        break;
                }
            }

            // Fill the shaded sides of movable props as well as the static room.
            var previous = SceneManager.GetActiveScene();
            if (previous != scene) SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.73f,.78f,.87f);
            if (previous != scene) SceneManager.SetActiveScene(previous);

            Floor(contacts);
            Portals();
            if (center) ClubCenter();
            else if (loft || dorm) Bedroom();
            else if (Alley || Reef) Boardwalk();
            else if (Range) ShootingRange();
            else SideRoom();
            if(!Alley && !Reef && !Range) Atlas();
            timber.Emit(scene, shader, "ClubHub maple", boards);
            paint.Emit(scene, shader, "ClubHub room finishes");
        }

        void SeparateDoors()
        {
            // Move each door's collider and lettering with its frame, away from the drawer.
            foreach (var o in roots)
            {
                if (o.name.StartsWith("CLUB CENTER") || o.name == "ENTER")
                    o.transform.position += Vector3.left * 1.65f;
                else if (o.name.StartsWith("SKYLINE LOFT"))
                    o.transform.position += Vector3.left * 1.28f;
            }
        }

        void Floor(List<Bounds> contacts)
        {
            float pitch = center || Alley || Range ? .27f : .115f;
            timber.Grid(timber.Floor(Vector3.zero),width+.02f,length+.02f,pitch,(x,z) =>
            {
                float edge = Mathf.Min(width*.5f-Mathf.Abs(x),length*.5f-Mathf.Abs(z));
                float bounce = Mathf.Lerp(.70f,.97f,Mathf.SmoothStep(0,1,edge/1.35f));
                float shade = 0;
                foreach (var b in contacts)
                {
                    float dx = Mathf.Max(0,Mathf.Abs(x-b.center.x)-b.extents.x);
                    float dz = Mathf.Max(0,Mathf.Abs(z-b.center.z)-b.extents.z);
                    float dist = dx*dx+dz*dz;
                    if (dist < 2) shade = Mathf.Max(shade,.27f*Mathf.Exp(-dist*16)+.12f*Mathf.Exp(-dist*2));
                }
                float sun = loft ? Mathf.Clamp01(1.7f-Mathf.Abs(x-z*.4f))*.14f : 0;
                if(Reef || Alley) return (Reef ? Paint(0x398094) : Paint(0x373358))*(bounce-shade);
                if(Range) return Paint(0x4A4F5C)*(bounce-shade);
                return new Color(bounce+sun-shade,bounce+sun*.7f-shade,bounce+.03f-shade*.86f);
            }, timber: true);
        }

        void Wall(Transform wall)
        {
            bool side = wall.name == "Side wall";
            float w = side ? length : width;
            Vector3 outward = Vector3.ProjectOnPlane(wall.position, Vector3.up).normalized;
            var panel = new Panel(paint, outward*(side ? width : length)*.5f,
                Vector3.Cross(Vector3.up,outward),Vector3.up);
            bool window = loft && outward.z > .9f;
            Color plaster = lounge ? Paint(0x453359) : loft ? Paint(0xC6E2EE) : dorm ? Paint(0xFFE0B5) : center ? Paint(0xD4EEDE) : Paint(0xA8B9CF);
            if(Alley) plaster=Plum;
            if(Reef) plaster=Pine;
            if(Range) plaster=Paint(0x5B6170);
            if (side) plaster = Color.Lerp(plaster, Paint(0x9CC4CB), .27f);
            if (!window)
            {
                paint.Grid(panel.Offset(0,height*.5f,0), w+.01f,height+.01f,.26f,(x,y) =>
                {
                    float edge = Mathf.Min(w*.5f-Mathf.Abs(x),height*.5f-Mathf.Abs(y));
                    float light = Mathf.SmoothStep(.77f,1f,edge/.87f);
                    float pool = Mathf.Cos(x * Mathf.PI * 2 / (center ? 4.65f : 3.35f));
                    return plaster * (light+.044f*pool + .04f*y/height);
                });
            }
            float rail = center ? 1.16f : .86f;
            panel.Rect(0,rail*.5f,w,rail,.01f,Ink,Color.Lerp(accent,Ink,.43f));
            panel.Box(0,rail,w,.062f,.052f,Maple);
            panel.Rect(0,rail+.073f,w,.035f,.016f,Gold);
            panel.Box(0,height-.135f,w,.24f,.13f,Ink);
            panel.Rect(0,height-.22f,w,.042f,.138f,Milk);
            int bays = Mathf.RoundToInt(w/(center ? 4.65f : 3.4f));
            for (int i=0; i<bays; i++)
            {
                float x=(i+.5f)*w/bays-w*.5f;
                if (!window)
                    panel.Box(x,height-.38f,center ? 2f : 1.36f,.085f,.133f,Milk);
                if (i!=0) panel.Box(x-w/bays*.5f,rail*.5f,.054f,rail,.034f,accent);
            }
            if (side || outward.z<0)
            {
                if(Reef) { Lagoon(panel,w); return; }
                float artWidth = center ? 7.3f : (loft ? 3.2f : 3.9f);
                if (loft && side) return;
                int count=center ? 3 : Alley ? 4 : 1;
                for (int i=0; i<count; i++)
                {
                    float x=(i-(count-1)*.5f)*(w/count);
                    Panorama(panel.Offset(x,center ? 3.36f : 2.17f,.022f), artWidth,
                        center ? 2.85f : 1.55f, lounge || i==1 || outward.x>0);
                }
            }
        }

        void Roof(Transform part, bool skylight)
        {
            var size=part.localScale;
            var ceiling=paint.Ceiling(part.position-Vector3.up*(size.y*.5f));
            if (skylight)
            {
                ceiling.Rect(0,0,size.x,size.z,0,Paint(0x7ACBED),Paint(0xFFF0CB));
                ceiling.Disc(-1.45f,.34f,.49f,.008f,Milk);
                return;
            }
            Color shade = Alley || Reef || Range ? Ink : lounge ? Paint(0x63577F) : center ? Paint(0x456682) : Paint(0xEFDCC3);
            int nx = Mathf.Max(1,Mathf.RoundToInt(size.x/(center ? 5.6f : 3.5f)));
            int ny = Mathf.Max(1,Mathf.RoundToInt(size.z/(center ? 6f : 4.5f)));
            float dx=size.x/nx, dy=size.z/ny;
            paint.Grid(ceiling,size.x,size.z,.32f,(x,z) =>
            {
                float u = Mathf.Cos((x/size.x+.5f)*nx*2*Mathf.PI);
                float v = Mathf.Cos((z/size.z+.5f)*ny*2*Mathf.PI);
                return Color.Lerp(shade*.79f,Milk,Mathf.Pow((2-u-v)*.25f,3)*.65f);
            });
            for(int i=1;i<nx;i++) ceiling.Box(-size.x*.5f+dx*i,0,.115f,size.z,.135f,center ? Ink : Maple);
            for(int j=1;j<ny;j++) ceiling.Box(0,-size.z*.5f+dy*j,size.x,.09f,.10f,center ? Ink : Maple);
            for(int i=0;i<nx;i++)
            for(int j=0;j<ny;j++)
            {
                float x=(i+.5f)*dx-size.x*.5f, y=(j+.5f)*dy-size.z*.5f;
                float r=center ? .94f : .48f;
                ceiling.Disc(x,y,r,.031f,Ink);
                ceiling.Disc(x,y,r*.92f,.048f,Gold);
                ceiling.Disc(x,y,r*.82f,.056f,Milk);
            }
        }

        void Landscape(Panel canvas, float w, float h, bool dusk)
        {
            canvas.Box(0,0,w+.14f,h+.14f,.056f,Ink);
            canvas.Rect(0,0,w,h,.064f,dusk ? Peach : Paint(0xFFE1AA),dusk ? Plum : Jade);
            canvas.Disc(.22f*w,.10f*h,.257f*h,.071f,Milk);
            var ridge = new[] { -.12f,.064f,.017f,.22f,-.046f,.075f,-.078f,-.17f,-.054f,-.12f,.042f };
            for (int layer=0;layer<3;layer++)
            {
                Color color = layer switch {
                    0 => dusk ? Paint(0xB36175) : Paint(0x7FB7B1),
                    1 => dusk ? Grape : Jade,
                    _ => dusk ? Ink : Pine
                };
                for(int i=0;i<10;i++)
                {
                    float d=.08f+layer*.009f;
                    Vector3 Peak(int k) => canvas.Point((k*.1f-.5f)*w,
                        h*(ridge[(k+layer*4)%ridge.Length]*(1-layer*.21f)-layer*.126f),d);
                    paint.Quad(canvas.Point((i*.1f-.5f)*w,-.5f*h,d),Peak(i),Peak(i+1),
                        canvas.Point((i*.1f-.4f)*w,-.5f*h,d),color*.8f,color);
                }
            }
            for(int i=0;i<3;i++)
            {
                float x=(.045f-i*.07f)*w, y=(i==1 ? .33f : .26f)*h;
                canvas.Stroke(x-.039f*h,y+.023f*h,x,y,.012f*h,.117f,Ink);
                canvas.Stroke(x,y,x+.044f*h,y+.031f*h,.012f*h,.117f,Ink);
            }
        }

        void Spark(Panel panel,float size,float depth,Color color)
        {
            Vector3 center = panel.Point(0,0,depth);
            Vector3 Ray(int i, float radius) => panel.Point(size*radius*Mathf.Cos(i*Mathf.PI/4),
                size*radius*Mathf.Sin(i*Mathf.PI/4),depth);
            for (int i=0; i<8; i+=2)
                paint.Quad(center,Ray(i+1,.32f),Ray(i,1),Ray(i-1,.32f),color,color);
        }

        void Portals()
        {
            foreach (var o in roots)
            {
                if (!o.TryGetComponent<ClubHubInteractable>(out var action) || action.Prompt?.StartsWith("Enter ") != true) continue;
                var pos = o.transform.position;
                var face = paint.Front(new Vector3(pos.x,0,pos.z-.07f));
                Color tint = o.name switch {
                    "NEON LANES" => Paint(0xff619b),
                    "CORAL COVE" => Paint(0x57ddff),
                    "SHOOTING RANGE" => Paint(0xffa53d),
                    "PRACTICE" => Peach,
                    "LOUNGE" => Paint(0xB7A1FF),
                    "SKYLINE LOFT portal" => Gold,
                    _ => Mint
                };
                if (o.name=="SKYLINE LOFT portal")
                {
                    var surround=face.Offset(0,0,-.27f);
                    foreach (int side in new[]{-1,1})
                        surround.Box(.88f*side,1.3f,.15f,2.6f,.38f,Maple);
                    surround.Box(0,2.63f,1.92f,.17f,.4f,Maple);
                }
                var arch=face.Offset(0,0,-.17f);
                foreach(int side in new[]{-1,1})
                {
                    arch.Box(side*.88f,1.3f,.19f,2.6f,.37f,Ink);
                    arch.Box(side*.88f,1.32f,.048f,2.46f,.382f,tint);
                    for(int i=0;i<4;i++) arch.Box(side*.88f,.28f+i*.17f,.17f,.06f,.39f,Maple);
                }
                arch.Box(0,2.61f,1.96f,.15f,.39f,Ink);
                arch.Rect(0,2.61f,1.52f,.044f,.397f,tint);
                face.Rect(0,1.27f,1.58f,2.46f,.003f,Milk,tint);
                var door=o.AddComponent<ClubHubShutters>();
                var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/ClubHub/Materials/BakedInterior.shader");
                for(int side=-1;side<=1;side+=2)
                {
                    var sheet=new InteriorMesh();
                    var leaf=sheet.Front(Vector3.zero);
                    leaf.Rect(0,0,.785f,2.46f,0,Ink,Color.Lerp(Ink,tint,.34f));
                    leaf.Rect(-side*.374f,0,.018f,2.44f,.001f,tint);
                    leaf.Rect(0,.21f,.76f,.015f,.002f,tint);
                    leaf.Ring(-side*.394f,.84f,.244f,.034f,.003f,tint,side==1?-90:90,180);
                    for(int i=0;i<3;i++)
                        leaf.Stroke(-side*.38f,-.5f-i*.145f,side*.37f,-.78f-i*.145f,.034f,.003f,tint);
                    leaf.Box(side*.26f,-.16f,.055f,.34f,.07f,Gold);
                    var part=sheet.Emit(scene,shader,"Sliding panel").transform;
                    part.position=pos+new Vector3(side*.394f,0,-.08f);
                    if(side<0) door.left=part; else door.right=part;
                }
                paint.Floor(new Vector3(pos.x,.012f,pos.z-.19f)).Ring(0,0,.82f,.06f,0,tint,180,180);
            }
        }

    }
}
