// v0.7.0: the four fighters. Run in the Editor, see Verification/README or DEVELOPMENT.md. Reads assets only.
using System.Linq;using System.Collections.Generic;using System.Reflection;using UnityEngine;using UnityEditor;
var log=new List<string>();int bad=0;
void Check(bool ok,string what){log.Add((ok?"PASS ":"FAILED ")+what);if(!ok)bad++;}
var game=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("OneArmOpen.RingGame")).First(t=>t!=null);
T Field<T>(string name)=>(T)game.GetField(name,BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
var names=Field<string[]>("SkinNames");var models=Field<string[]>("SkinModels");var accents=Field<Color[]>("SkinAccents");
Check(names.Length==4&&models.Length==4&&accents.Length==4,"four skins, each with a name, a model and a button colour");
var parts=new[]{"Body","Shorts","Head","Upper","Forearm","Glove","ThighL","ShinL","BootL","ThighR","ShinR","BootR"};
var faces=new[]{"FaceCalm","FaceHurt","FaceOut","FaceBlink"};
var bodies=new Dictionary<string,Vector3>();float widest=0;
foreach(var model in models)
{
    var g=Resources.Load<GameObject>(model);Check(g,model+" can be loaded");if(!g)continue;
    Check(parts.All(p=>g.transform.Find(p)),model+" has all twelve parts of the skeleton");
    var head=g.transform.Find("Head");
    Check(faces.All(p=>head.Find(p)),model+" has a calm, a hurt, a knocked-out and a blinking face");
    Check(faces.Count(p=>head.Find(p).gameObject.activeSelf)==1,model+" shows one face at a time");
    Check(!g.GetComponentInChildren<Collider>(true)&&!g.GetComponentInChildren<Rigidbody>(true)&&!g.GetComponentInChildren<Joint>(true),model+" brings no physics of its own");
    var renderers=g.GetComponentsInChildren<MeshRenderer>(true);
    Check(renderers.Select(r=>r.sharedMaterial).Distinct().Count()==1&&renderers.All(r=>r.sharedMaterials.Length==1),model+" uses one material");
    int tris=g.GetComponentsInChildren<MeshFilter>(false).Sum(m=>m.sharedMesh.triangles.Length/3);
    Check(tris<=3500,model+" stays simple: "+tris+" triangles on screen");
    var size=head.GetComponent<MeshFilter>().sharedMesh.bounds.size;
    Check(size.x>.52f&&size.x<.7f&&size.y>.6f&&size.y<.72f,model+" head fits the head that can be hit: "+size.ToString("F2"));
    foreach(var p in parts.Where(p=>p!="Head")){var s=g.transform.Find(p).GetComponent<MeshFilter>().sharedMesh.bounds.size;if(!bodies.ContainsKey(p))bodies[p]=s;widest=Mathf.Max(widest,p=="Body"?0:(s-bodies[p]).magnitude,p=="Body"?(s-bodies[p]).magnitude-.05f:0);}
}
Check(widest<.01f,"all four have the same body, to the centimetre (clothes on the chest may add 5): "+widest.ToString("F3")+" m");
foreach(var m in new[]{"FighterBlue","FighterCoral","RingSky","RingSurface"})Check(Resources.Load<Material>(m),m+" can be loaded");
var a=Resources.Load<Material>("FighterBlue");var b=Resources.Load<Material>("FighterCoral");
Check(a.shader==b.shader&&a.mainTexture!=b.mainTexture,"the corners differ only in their palette");
return (bad==0?"ALL PASS ":bad+" FAILED ")+log.Count+"\n"+string.Join("\n",log);
