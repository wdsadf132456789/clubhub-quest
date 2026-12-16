using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
using System.Reflection;
namespace ClubHub.Editor
{
    public static class AtlasPreview
    {
        public static void Capture()
        {
            void Initialize(Component obj,string method) => obj.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(obj,null);
            Directory.CreateDirectory("MapPreviews");
            foreach(string name in new[]{"ShootingRange","NeonLanes","CoralCove","DormRoom","LoftDorm","PracticeRoom","LoungeRoom","ClubCenter"})
            {
                var scene=EditorSceneManager.OpenScene("Assets/ClubHub/Scenes/"+name+".unity");
                ClubHubInteriorBake.Decorate(scene);
                foreach(var obj in scene.GetRootGameObjects())
                {
                    if(obj.TryGetComponent<ClubHubSign>(out var sign)) Initialize(sign,"Awake");
                    if(obj.TryGetComponent<ClubHubBoardwalk>(out var game)) Initialize(game,"Start");
                    if(obj.TryGetComponent<ClubHubRange>(out var range)) Initialize(range,"Start");
                    if(obj.TryGetComponent<ClubHubArcade>(out var arcade)) Initialize(arcade,"Start");
                }
                if(name=="ClubCenter")
                {
                    var type=typeof(ClubHubSign).Assembly.GetType("ClubHub.ClubHubQuestPlayground");
                    var playground=type?.GetMethod("InScene",BindingFlags.Static|BindingFlags.NonPublic)?.Invoke(null,new object[]{scene}) as Component;
                    if(playground && playground.transform.childCount==0) Initialize(playground,"Awake");
                }
                var cam=new GameObject("Preview lens").AddComponent<Camera>();
                cam.nearClipPlane=.04f;

                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=new Color(.55f,.81f,.94f);
                var rt=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.ARGB32);
                cam.targetTexture=rt;
                var frame=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                void Shot(string suffix, Vector3 eye,Vector3 aim,float fov)
                {
                    cam.transform.position=eye;
                    cam.transform.LookAt(aim);
                    cam.fieldOfView=fov;
                    cam.Render();
                    cam.Render();
                    RenderTexture.active=rt;
                    frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                    frame.Apply();
                    File.WriteAllBytes("MapPreviews/"+name+suffix+".png",frame.EncodeToPNG());
                    RenderTexture.active=null;
                }
                if(name=="ClubCenter")
                {
                    Shot("",new Vector3(-.7f,2.1f,-10.9f),new Vector3(-1,2.3f,3),64);
                    Shot("-Court",new Vector3(12.7f,3.8f,-7.4f),new Vector3(4.5f,1.3f,3.6f),61);
                    Shot("-Playground",new Vector3(-8.6f,1.8f,1.5f),new Vector3(-11.35f,1.45f,7),59);
                }
                else if(name=="ShootingRange")
                {
                    Shot("",new Vector3(0,2.2f,-10.8f),new Vector3(0,1.3f,4),66);
                    Shot("-Angle",new Vector3(-6.2f,1.7f,-8.4f),new Vector3(1,1.2f,5),64);
                }
                else if(name=="NeonLanes")
                {
                    Shot("",new Vector3(0,2.65f,-9.1f),new Vector3(0,1,3),68);
                    Shot("-Angle",new Vector3(-8.2f,1.52f,-6.8f),new Vector3(-6,1,3),68);
                }
                else
                {
                    bool home=name=="DormRoom"||name=="LoftDorm";
                    Shot("",new Vector3(home?0:1.55f,home?1.86f:2.1f,-4.04f),new Vector3(home?0:-.92f,name=="LoftDorm"?2.13f:1.14f,1.8f),home?72:65);
                    Shot("-Angle",new Vector3(4.22f,2.36f,-3.87f),new Vector3(-1.32f,1.55f,1.58f),65);
                }
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(frame);
            }
        }
    }
}
