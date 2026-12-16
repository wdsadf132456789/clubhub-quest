using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ClubHub.Editor
{
    // One static mesh per finish. All coordinates and paint are baked in the Editor.
    internal sealed class InteriorMesh
    {
        readonly List<Vector3> vertices = new();
        readonly List<Color32> colors = new();
        readonly List<Vector2> uv = new();
        readonly List<int> indices = new();

        int Add(Vector3 position, Color color, Vector2 tex = default)
        {
            vertices.Add(position);
            colors.Add(new Color(color.r, color.g, color.b, 1));
            uv.Add(tex);
            return vertices.Count - 1;
        }

        void Face(int a, int b, int c, int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }

        internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color bottom, Color top)
        {
            Face(Add(a,bottom), Add(b,top), Add(c,top), Add(d,bottom));
        }

        internal void Grid(Panel panel, float width, float height, float pitch,
            Func<float,float,Color> shade, bool timber = false)
        {
            int nx = Mathf.CeilToInt(width / pitch);
            int ny = Mathf.CeilToInt(height / pitch);
            for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = width * (i / (float)nx - .5f);
                float y = height * (j / (float)ny - .5f);
                int k = Add(panel.Point(x,y), shade(x,y), timber ? new Vector2(y/4.8f,x/2.4f) : default);
                if (i > 0 && j > 0) Face(k-nx-2, k-1, k, k-nx-1);
            }
        }

        // A 2D coordinate frame for a wall, a sign or the playing surface. Positive depth faces the viewer.
        internal readonly struct Panel
        {
            readonly InteriorMesh mesh;
            readonly Vector3 origin, right, up, normal;
            internal Panel(InteriorMesh mesh, Vector3 center, Vector3 right, Vector3 up)
            {
                this.mesh = mesh;
                origin = center;
                this.right = right;
                this.up = up;
                normal = Vector3.Cross(up,right);
            }

            internal Vector3 Point(float x, float y, float depth = 0) => origin + right*x + up*y + normal*depth;
            internal Panel Offset(float x, float y, float depth) => new(mesh, Point(x,y,depth), right, up);

            internal void Rect(float x, float y, float w, float h, float depth, Color color, Color? top = null)
            {
                float l=x-w*.5f, r=x+w*.5f, b=y-h*.5f, t=y+h*.5f;
                mesh.Quad(Point(l,b,depth),Point(l,t,depth),Point(r,t,depth),Point(r,b,depth),color,top ?? color);
            }

            internal void Stroke(float x1, float y1, float x2, float y2, float width, float depth, Color color)
            {
                Vector3 a = Point(x1,y1,depth), b = Point(x2,y2,depth);
                Vector3 edge = Vector3.Cross(b-a,normal).normalized * (width*.5f);
                mesh.Quad(a-edge,a+edge,b+edge,b-edge,color,color);
            }

            internal void Ring(float x, float y, float radius, float width, float depth, Color color,
                float start = 0f, float span = 360f, int steps = 48)
            {
                int prevOuter = 0, prevInner = 0;
                for (int i=0; i<=steps; i++)
                {
                    float a = (start + span*i/steps) * Mathf.Deg2Rad;
                    Vector3 dir = right*Mathf.Cos(a) + up*Mathf.Sin(a);
                    Vector3 center = Point(x,y,depth);
                    int outer = mesh.Add(center+dir*radius,color);
                    int inner = mesh.Add(center+dir*(radius-width),color);
                    if (i>0) mesh.Face(prevInner,inner,outer,prevOuter);
                    prevOuter = outer;
                    prevInner = inner;
                }
            }

            internal void Disc(float x, float y, float radius, float depth, Color color, int steps = 40)
            {
                int center = mesh.Add(Point(x,y,depth),color);
                for (int i=0; i<=steps; i++)
                {
                    float a = i * (2*Mathf.PI/steps);
                    int next = mesh.Add(Point(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a),depth),color);
                    if (i==0) continue;
                    mesh.indices.Add(center); mesh.indices.Add(next); mesh.indices.Add(next-1);
                }
            }

            internal void Box(float x, float y, float width, float height, float depth, Color color)
            {
                var a = Point(x-width*.5f,y-height*.5f);
                var b = a + up*height;
                var c = b + right*width;
                var d = a + right*width;
                var f = normal*depth;
                mesh.Quad(a+f,b+f,c+f,d+f,color*.89f,color);
                mesh.Quad(d,c,b,a,color*.7f,color*.8f);
                mesh.Quad(a,b,b+f,a+f,color*.68f,color*.83f);
                mesh.Quad(d+f,c+f,c,d,color*.77f,color*.89f);
                mesh.Quad(b+f,b,c,c+f,color*1.08f,color*1.08f);
                mesh.Quad(a,a+f,d+f,d,color*.69f,color*.69f);
            }
        }

        internal Panel Front(Vector3 center) => new(this, center, Vector3.right,Vector3.up);
        internal Panel Floor(Vector3 center) => new(this, center, Vector3.right,Vector3.forward);
        internal Panel Ceiling(Vector3 center) => new(this, center, Vector3.right,Vector3.back);

        internal GameObject Emit(Scene scene, Shader shader, string name, Texture texture = null)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go,scene);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var material = new Material(shader) { name = name };
            if (texture) material.mainTexture = texture;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }
    }
}
