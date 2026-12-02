using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    /// <summary>Shared 44-triangle bevelled clothing mesh; highlights read without a texture or per-character mesh.</summary>
    internal static class ExplorerCraftMesh
    {
        private static Mesh box;
        internal static Mesh SoftBox => box ? box : box = BuildBox();

        private static Mesh BuildBox()
        {
            const float outer = .5f, inner = .425f;
            var vertices = new List<Vector3>(96);
            var indices = new List<int>(132);
            var uv = new List<Vector2>(96);
            void Face(params Vector3[] points)
            {
                Vector3 center=Vector3.zero;
                for(int i=0;i<points.Length;i++) center+=points[i];
                center/=points.Length;
                bool reverse=Vector3.Dot(Vector3.Cross(points[1]-points[0],points[2]-points[0]),center)<0;
                int first=vertices.Count;
                for(int i=0;i<points.Length;i++)
                {
                    var p=points[i];vertices.Add(p);
                    uv.Add(Mathf.Abs(center.y)>.4f ? new Vector2(p.x+.5f,p.z+.5f) : Mathf.Abs(center.x)>.4f ? new Vector2(p.z+.5f,p.y+.5f) : new Vector2(p.x+.5f,p.y+.5f));
                }
                for(int i=1;i<points.Length-1;i++)
                { indices.Add(first);indices.Add(first+(reverse?i+1:i));indices.Add(first+(reverse?i:i+1)); }
            }
            for(int axis=0;axis<3;axis++)
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int a=(axis+1)%3,b=(axis+2)%3;
                    var p=new Vector3[4];
                    for(int i=0;i<4;i++) { p[i][axis]=sign*outer;p[i][a]=i==0||i==3?-inner:inner;p[i][b]=i<2?-inner:inner; }
                    Face(p);
                }
            for(int a=0;a<3;a++)
                for(int b=a+1;b<3;b++)
                    for(int sa=-1;sa<=1;sa+=2)
                        for(int sb=-1;sb<=1;sb+=2)
                        {
                            int c=3-a-b;var p=new Vector3[4];
                            p[0][a]=sa*outer;p[0][b]=sb*inner;p[0][c]=-inner;
                            p[1][a]=sa*inner;p[1][b]=sb*outer;p[1][c]=-inner;
                            p[2]=p[1];p[2][c]=inner;p[3]=p[0];p[3][c]=inner;Face(p);
                        }
            for(int x=-1;x<=1;x+=2)
                for(int y=-1;y<=1;y+=2)
                    for(int z=-1;z<=1;z+=2)
                        Face(new Vector3(x*outer,y*inner,z*inner),new Vector3(x*inner,y*outer,z*inner),new Vector3(x*inner,y*inner,z*outer));
            var mesh=new Mesh { name="Numerion / shared forty-four triangle tailored soft box" };
            mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
    }
}
