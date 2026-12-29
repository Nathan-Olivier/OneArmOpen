using System.Collections.Generic;
using UnityEngine;

namespace OneArmOpen
{
    // The world around the ring: a sky, a sea and a few cartoon islands. Only for show.
    // Everything solid here is one mesh with one material, and nothing here casts a shadow.
    public sealed partial class RingGame
    {
        const float SeaLevel=-2.75f;
        // The spout has to rise over the edge, or nobody in the ring would see it.
        const float SplashTime=1.7f;
        enum Paint { Sea, Foam, Sand, Grass, Trunk, Leaf, Autumn, Hull, Stripe, Cloud, Count }
        static readonly Color32[] Paints={ new(28,140,214,255), new(214,244,255,255), new(255,222,140,255), new(104,204,72,255),
            new(140,88,54,255), new(52,168,70,255), new(255,152,44,255), new(36,58,110,255), new(255,250,236,255), new(255,255,255,255) };
        // Horizon and zenith per map, in the order of Arena.
        static readonly (Color32 low,Color32 high)[] Skies={ (new(190,236,255,255),new(34,132,232,255)), (new(255,226,170,255),new(244,122,84,255)),
            (new(236,248,255,255),new(112,182,240,255)), (new(190,236,255,255),new(34,132,232,255)) };
        Transform sea, islands, clouds, dome;
        Texture2D skyTexture, paintTexture;
        readonly Transform[] drops=new Transform[9];
        Material scenery;
        Vector3 splashSpot;
        float splashAt=-9;

        // Collects simple smooth shapes into one mesh. Each shape takes its colour from the paint texture.
        sealed class Shapes
        {
            readonly List<Vector3> points=new(), normals=new();
            readonly List<Vector2> uvs=new();
            readonly List<int> triangles=new();
            // A squashed ball. from and to cut it: 0 is the bottom, 1 the top.
            internal void Ball(Vector3 at,Vector3 size,Paint paint,int sides=10,int rings=6,float from=0,float to=1)
            {
                int start=points.Count;
                for(int r=0;r<=rings;r++)
                {
                    float a=Mathf.PI*(Mathf.Lerp(from,to,r/(float)rings)-.5f), y=Mathf.Sin(a), wide=Mathf.Cos(a);
                    for(int s=0;s<=sides;s++)
                    {
                        float b=s*Mathf.PI*2/sides;
                        var p=new Vector3(Mathf.Cos(b)*wide,y,Mathf.Sin(b)*wide);
                        Point(at+Vector3.Scale(p,size),new Vector3(p.x/size.x,p.y/size.y,p.z/size.z).normalized,paint);
                    }
                }
                Grid(start,rings,sides);
            }
            // A tube, a cone or a flat ring, from radius a at height a to radius b at height b.
            internal void Tube(Vector3 at,float radiusA,float heightA,float radiusB,float heightB,Paint paint,int sides=8)
            {
                int start=points.Count;
                float slope=radiusA-radiusB, rise=heightB-heightA;
                for(int r=0;r<2;r++)
                for(int s=0;s<=sides;s++)
                {
                    float b=s*Mathf.PI*2/sides;
                    var side=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                    Point(at+side*(r==0?radiusA:radiusB)+Vector3.up*(r==0?heightA:heightB),(side*rise+Vector3.up*slope).normalized,paint);
                }
                Grid(start,1,sides);
            }
            internal void Box(Vector3 at,Vector3 size,Paint paint)
            {
                for(int axis=0;axis<3;axis++)
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 n=Vector3.zero, u=Vector3.zero, v=Vector3.zero;
                    n[axis]=sign; u[(axis+1)%3]=1; v[(axis+2)%3]=sign;
                    int start=points.Count;
                    for(int k=0;k<4;k++) Point(at+Vector3.Scale(n+u*(k%2*2-1)+v*(k/2*2-1),size*.5f),n,paint);
                    triangles.AddRange(new[]{start,start+1,start+2,start+2,start+1,start+3});
                }
            }
            void Point(Vector3 p,Vector3 n,Paint paint)
            {
                points.Add(p); normals.Add(n); uvs.Add(new Vector2(((int)paint+.5f)/(int)Paint.Count,.5f));
            }
            void Grid(int start,int rings,int sides)
            {
                for(int r=0;r<rings;r++)
                for(int s=0;s<sides;s++)
                {
                    int a=start+r*(sides+1)+s, b=a+sides+1;
                    triangles.AddRange(new[]{a,b,a+1,a+1,b,b+1});
                }
            }
            internal Mesh Build(string name)
            {
                var mesh=new Mesh{name=name};
                mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0,uvs); mesh.SetTriangles(triangles,0);
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        void BuildScenery()
        {
            paintTexture=new Texture2D((int)Paint.Count,1,TextureFormat.RGBA32,false){name="Paint",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            paintTexture.SetPixels32(Paints);
            paintTexture.Apply(false,true);
            var paint=scenery=Surface("Scenery",Color.white);
            paint.mainTexture=paintTexture;
            paint.SetFloat("_Smoothness",0);

            var shapes=new Shapes();
            shapes.Tube(new Vector3(0,SeaLevel,0),128,0,0,0,Paint.Sea,32);
            // The ring floats: a hull, a white line and foam around it.
            const float half=RingMatch.Edge;
            shapes.Box(new Vector3(0,-1.7f,0),new Vector3(half*1.93f,2.55f,half*1.93f),Paint.Hull);
            shapes.Box(new Vector3(0,-1.05f,0),new Vector3(half*1.945f,.3f,half*1.945f),Paint.Stripe);
            for(int side=0;side<4;side++)
            {
                var out2=Quaternion.Euler(0,side*90,0);
                shapes.Box(out2*new Vector3(0,SeaLevel+.02f,half*1.03f),side%2==0?new Vector3(half*2.2f,.05f,.5f):new Vector3(.5f,.05f,half*2.2f),Paint.Foam);
            }
            var random=new System.Random(7);
            float Any(float from,float to)=>from+(float)random.NextDouble()*(to-from);
            for(int k=0;k<34;k++)
            {
                float a=Any(0,Mathf.PI*2), r=Any(11,60);
                shapes.Box(new Vector3(Mathf.Cos(a)*r,SeaLevel+.02f,Mathf.Sin(a)*r),new Vector3(Any(.8f,2.4f),.03f,.13f),Paint.Foam);
            }
            sea=Scene("Sea",shapes,paint,transform);

            shapes=new Shapes();
            // Direction in degrees, distance, size and number of trees. Two of them stand behind the lobby fighters.
            foreach(var (angle,far,size,trees) in new[]{(4f,31f,6.4f,3),(32f,44f,8f,4),(77f,27f,4f,1),(121f,38f,7f,3),(178f,30f,5.4f,2),(214f,46f,9f,4),(262f,28f,4.4f,1),(318f,36f,6f,3)})
            {
                var at=Quaternion.Euler(0,angle,0)*new Vector3(0,SeaLevel,far);
                shapes.Ball(at,new Vector3(size*1.16f,size*.13f,size*1.02f),Paint.Sand,14,3,.5f);
                shapes.Ball(at+Vector3.up*.1f,new Vector3(size*.92f,size*.36f,size*.8f),Paint.Grass,14,4,.5f);
                for(int t=0;t<trees;t++)
                {
                    float b=t*2.4f+angle, tall=Any(2.6f,4.4f);
                    var foot=at+new Vector3(Mathf.Cos(b),0,Mathf.Sin(b))*size*(trees==1?0:.42f)+Vector3.up*size*.27f;
                    shapes.Tube(foot,.32f,0,.2f,tall,Paint.Trunk,7);
                    shapes.Ball(foot+Vector3.up*(tall+.7f),new Vector3(1.6f,1.45f,1.6f)*Any(.85f,1.2f),(t+trees)%3==0?Paint.Autumn:Paint.Leaf,10,6);
                }
            }
            islands=Scene("Islands",shapes,paint,transform);

            shapes=new Shapes();
            for(int k=0;k<11;k++)
            {
                float a=k*Mathf.PI*2/11+Any(-.2f,.2f), r=Any(68,96), s=Any(3.4f,6.2f);
                var at=new Vector3(Mathf.Cos(a)*r,Any(15,40),Mathf.Sin(a)*r);
                var along=new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a));
                shapes.Ball(at,Vector3.one*s,Paint.Cloud,10,6);
                shapes.Ball(at+along*s*1.15f-Vector3.up*s*.2f,Vector3.one*s*.72f,Paint.Cloud,9,5);
                shapes.Ball(at-along*s*1.2f-Vector3.up*s*.24f,Vector3.one*s*.66f,Paint.Cloud,9,5);
            }
            clouds=Scene("Clouds",shapes,paint,transform);

            var template=Resources.Load<Material>("RingSky");
            if(template)
            {
                skyTexture=new Texture2D(1,64,TextureFormat.RGBA32,false){name="Sky",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
                var sky=new Material(template){name="Sky",mainTexture=skyTexture};
                materials.Add(sky);
                var ball=new Mesh{name="Sky"};
                const int around=20, up=10;
                var points=new List<Vector3>(); var uvs=new List<Vector2>(); var triangles=new List<int>();
                for(int r=0;r<=up;r++)
                for(int s=0;s<=around;s++)
                {
                    float a=Mathf.Lerp(-.12f,Mathf.PI*.5f,r/(float)up), b=s*Mathf.PI*2/around;
                    points.Add(new Vector3(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(a),Mathf.Cos(a)*Mathf.Sin(b))*132);
                    uvs.Add(new Vector2(.5f,Mathf.Clamp01(Mathf.Sin(a))));
                }
                for(int r=0;r<up;r++)
                for(int s=0;s<around;s++)
                {
                    int a=r*(around+1)+s, b=a+around+1;
                    triangles.AddRange(new[]{a,a+1,b,a+1,b+1,b});
                }
                ball.SetVertices(points); ball.SetUVs(0,uvs); ball.SetTriangles(triangles,0); ball.RecalculateBounds();
                dome=Hang("Sky",ball,sky,transform);
            }
            var white=Surface("Splash",Paints[(int)Paint.Foam]);
            BuildPuffs(white);
            for(int k=0;k<drops.Length;k++)
            {
                drops[k]=Solid("Splash",PrimitiveType.Sphere,Vector3.zero,Vector3.one,white,transform);
                drops[k].GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                drops[k].gameObject.SetActive(false);
            }
        }

        Transform Scene(string name,Shapes shapes,Material material,Transform parent) => Hang(name,shapes.Build(name),material,parent);
        Transform Hang(string name,Mesh mesh,Material material,Transform parent)
        {
            arenaMeshes.Add(mesh);
            var item=new GameObject(name);
            item.transform.SetParent(parent,false);
            item.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            return item.transform;
        }

        void PaintSky(Arena map)
        {
            var (low,high)=Skies[(int)map==(int)Arena.Roof?1:(int)map==(int)Arena.Ice?2:0];
            ringCamera.backgroundColor=low;
            // A rooftop has no sea around it.
            sea.gameObject.SetActive(map!=Arena.Roof);
            islands.gameObject.SetActive(map!=Arena.Roof);
            if(!skyTexture) return;
            var pixels=new Color32[64];
            for(int i=0;i<64;i++) pixels[i]=Color32.Lerp(low,high,1-Mathf.Pow(1-i/63f,2.6f));
            skyTexture.SetPixels32(pixels);
            skyTexture.Apply(false);
        }

        void SceneryFrame()
        {
            clouds.localRotation=Quaternion.Euler(0,Time.time*.35f,0);
            for(int i=0;i<2;i++)
            {
                bool under=puppets[i].Joints[Hip].y<SeaLevel;
                if(under && !puppets[i].Wet && sea.gameObject.activeSelf) { splashSpot=puppets[i].Joints[Hip]; splashAt=Time.time; PlayEffect(4); }
                puppets[i].Wet=under;
            }
            PuffFrame();
            float risen=IslandsNow();
            islands.localScale=new Vector3(1,risen,1);
            islands.localPosition=Vector3.up*(SeaLevel*(1-risen));
            float t=Time.time-splashAt;
            bool wet=t<SplashTime;
            for(int k=0;k<drops.Length;k++)
            {
                if(drops[k].gameObject.activeSelf!=wet) drops[k].gameObject.SetActive(wet);
                if(!wet) continue;
                float a=k*2.4f, out2=(.5f+k%3*.3f)*t;
                drops[k].position=new Vector3(splashSpot.x+Mathf.Cos(a)*out2,SeaLevel+(6.4f+k%4*1.2f)*t-5.2f*t*t,splashSpot.z+Mathf.Sin(a)*out2);
                drops[k].localScale=Vector3.one*(.62f-.09f*(k%4))*(1-t/SplashTime);
            }
        }

        void DisposeScenery()
        {
            if(skyTexture) Destroy(skyTexture);
            if(paintTexture) Destroy(paintTexture);
        }
    }
}
