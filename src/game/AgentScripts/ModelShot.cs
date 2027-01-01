using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq;
/// Pictures of one character prefab as the game shows it (own armour, weapon, idle animation) in a neutral studio. Reads Temp/model.txt: "Prefab tag". Use: ng.sh model Warden before
public static class ModelShot {
  public static string Go(){
    var arg=File.ReadAllText("Temp/model.txt").Trim().Split(' '); string id=arg[0],tag=arg.Length>1?arg[1]:"now";
    if(EditorApplication.isPlaying) return "ERROR: stop Play first"; for(int i=0;i<EditorSceneManager.sceneCount;i++) if(EditorSceneManager.GetSceneAt(i).isDirty) return "ERROR: the open scene has unsaved changes";
    string was=EditorSceneManager.GetActiveScene().path; EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); string log="";
    try{
      RenderSettings.fog=false; RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor=new Color(.34f,.36f,.40f); RenderSettings.ambientEquatorColor=new Color(.24f,.24f,.25f); RenderSettings.ambientGroundColor=new Color(.13f,.12f,.11f);
      RenderSettings.defaultReflectionMode=UnityEngine.Rendering.DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture=Sky(); RenderSettings.reflectionIntensity=1f;
      Lamp(new Vector3(38,-150,0),1.15f,new Color(1f,.95f,.88f),true); Lamp(new Vector3(20,115,0),.35f,new Color(.75f,.85f,1f),false); Lamp(new Vector3(30,15,0),.4f,new Color(.85f,.92f,1f),false);
      var body=new GameObject("Hero").transform; var inner=new GameObject("Body").transform; inner.SetParent(body,false);
      var v=TypeO.CharacterVisual.Attach(inner,id,1f,new Color(.42f,.4f,.38f)); if(v==null) return "ERROR: no prefab "+id;
      var a=v.Animator; if(a!=null){ a.cullingMode=AnimatorCullingMode.AlwaysAnimate; a.Rebind(); a.applyRootMotion=false; a.Update(0f); for(int i=0;i<40;i++) a.Update(1/30f); }
      foreach(var s in v.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender=true; foreach(var t in v.GetComponentsInChildren<TrailRenderer>()) t.enabled=false;
      int tri=0; foreach(var r in v.GetComponentsInChildren<Renderer>()){ var m=r is SkinnedMeshRenderer k?k.sharedMesh:(r.TryGetComponent<MeshFilter>(out var mf)?mf.sharedMesh:null); if(m!=null) for(int i=0;i<m.subMeshCount;i++) tri+=(int)m.GetIndexCount(i)/3; }
      var cam=new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.19f,.19f,.205f); cam.fieldOfView=20; cam.nearClipPlane=.1f; cam.farClipPlane=30; cam.allowHDR=true;
      var head=a!=null&&a.isHuman?a.GetBoneTransform(HumanBodyBones.Head).position+Vector3.up*.05f:new Vector3(0,1.6f,0); Directory.CreateDirectory("Temp/shots");
      Shot(cam,id,tag,"0front",25,new Vector3(0,.95f,0),6.3f); Shot(cam,id,tag,"1side",90,new Vector3(0,.95f,0),6.3f); Shot(cam,id,tag,"2back",200,new Vector3(0,.95f,0),6.3f); Shot(cam,id,tag,"3close",18,head+Vector3.down*.08f,2.1f);
      log=$"model {id} {tag}: {tri} triangles, height {TypeO.CharacterVisual.Height(v.gameObject):F2}, scale {v.transform.localScale.y:F3}, skin weights {QualitySettings.skinWeights}, parts {v.GetComponentsInChildren<Renderer>().Length}";
    } finally { if(was!="") EditorSceneManager.OpenScene(was); else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
    return log; }
  /// The same model in motion: walk, run, every attack, dodge, leap, death; each from the front and from behind. Use: ng.sh moves Warden after
  public static string Moves(){
    var arg=File.ReadAllText("Temp/model.txt").Trim().Split(' '); string id=arg[0],tag=arg.Length>1?arg[1]:"now"; if(EditorApplication.isPlaying) return "ERROR: stop Play first"; for(int i=0;i<EditorSceneManager.sceneCount;i++) if(EditorSceneManager.GetSceneAt(i).isDirty) return "ERROR: the open scene has unsaved changes";
    string was=EditorSceneManager.GetActiveScene().path; EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); string log="";
    try{
      RenderSettings.fog=false; RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor=new Color(.5f,.52f,.56f); RenderSettings.ambientEquatorColor=new Color(.36f,.36f,.37f); RenderSettings.ambientGroundColor=new Color(.2f,.19f,.18f); RenderSettings.defaultReflectionMode=UnityEngine.Rendering.DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture=Sky();
      Lamp(new Vector3(38,-150,0),1.15f,new Color(1f,.95f,.88f),true); Lamp(new Vector3(20,115,0),.35f,new Color(.75f,.85f,1f),false); Lamp(new Vector3(30,15,0),.6f,new Color(.85f,.92f,1f),false);
      var inner=new GameObject("Body").transform; var v=TypeO.CharacterVisual.Attach(inner,id,1f,new Color(.42f,.4f,.38f)); if(v==null) return "ERROR: no prefab "+id; var a=v.Animator; a.cullingMode=AnimatorCullingMode.AlwaysAnimate; a.applyRootMotion=false; foreach(var s in v.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender=true; foreach(var t in v.GetComponentsInChildren<TrailRenderer>()) t.enabled=false;
      var cam=new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.24f,.24f,.26f); cam.fieldOfView=20; cam.nearClipPlane=.1f; cam.farClipPlane=30; int n=0;
      var P=new System.Collections.Generic.HashSet<string>(a.parameters.Select(p=>p.name)); void Step(float t){ for(float x=0;x<t;x+=1/60f) a.Update(1/60f); }
      void Take(string name,float speed,string trig,int index,float at){ a.Rebind(); a.Update(0); if(P.Contains("MoveRate")) a.SetFloat("MoveRate",1); if(P.Contains("AttackRate")) a.SetFloat("AttackRate",1/.35f); a.SetFloat("Speed",speed); Step(.6f); if(trig!=null){ if(!P.Contains(trig)) return; if(trig=="Attack"&&P.Contains("AttackIndex")) a.SetInteger("AttackIndex",index); if(trig=="Dead") a.SetBool("Dead",true); else a.SetTrigger(trig); } Step(at);
        var c=a.isHuman?a.GetBoneTransform(HumanBodyBones.Hips).position:new Vector3(0,.95f,0); c.y=Mathf.Clamp(c.y,.5f,1.1f); foreach(var (side,yaw) in new[]{("f",25f),("b",205f)}) Shot(cam,id,tag+"-move",$"m{n:00}{side}_{name}",yaw,c,6.9f); n++; }
      Take("walk",1.6f,null,0,.35f); Take("run1",4.5f,null,0,.20f); Take("run2",4.5f,null,0,.45f); Take("hit1",0,"Attack",0,.33f); Take("hit2",0,"Attack",1,.33f); Take("hit3",0,"Attack",2,.33f); Take("heavy",0,"Heavy",0,.33f); Take("leap",0,"Leap",0,.30f); Take("dodge",0,"Dodge",0,.20f); Take("dead",0,"Dead",0,2.2f);
      log=$"moves {id} {tag}: {n} poses";
    } finally { if(was!="") EditorSceneManager.OpenScene(was); else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); }
    return log; }
  static void Lamp(Vector3 r,float k,Color c,bool sh){ var l=new GameObject("Lamp").AddComponent<Light>(); l.type=LightType.Directional; l.transform.eulerAngles=r; l.intensity=k; l.color=c; l.shadows=sh?LightShadows.Soft:LightShadows.None; l.renderingLayerMask=~0; }
  static Cubemap Sky(){ const int N=64; var c=new Cubemap(N,TextureFormat.RGBAHalf,true); for(int f=0;f<6;f++){ var p=new Color[N*N]; for(int y=0;y<N;y++) for(int x=0;x<N;x++){ float u=(x+.5f)/N*2-1,w=1-(y+.5f)/N*2; var d=(f==0?new Vector3(1,w,-u):f==1?new Vector3(-1,w,u):f==2?new Vector3(u,1,-w):f==3?new Vector3(u,-1,w):f==4?new Vector3(u,w,1):new Vector3(-u,w,-1)).normalized;
        float s=Mathf.SmoothStep(0,1,d.y*.5f+.5f); var q=Color.Lerp(new Color(.07f,.065f,.06f),new Color(.42f,.45f,.5f),s); q+=new Color(.75f,.72f,.66f)*Mathf.SmoothStep(.86f,.95f,Vector3.Dot(d,new Vector3(.5f,.6f,.62f).normalized)); q+=new Color(.35f,.4f,.5f)*Mathf.SmoothStep(.88f,.96f,Vector3.Dot(d,new Vector3(-.85f,.35f,-.35f).normalized)); q.a=1; p[y*N+x]=q; } c.SetPixels(p,(CubemapFace)f); } c.Apply(true); return c; }
  static void Shot(Camera cam,string id,string tag,string name,float yaw,Vector3 at,float dist){
    const int W=900,H=1200; cam.transform.position=at+Quaternion.Euler(0,yaw,0)*new Vector3(0,.09f,1)*dist; cam.transform.LookAt(at); var rt=new RenderTexture(W,H,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=8}; cam.targetTexture=rt; cam.Render(); cam.Render();
    var old=RenderTexture.active; RenderTexture.active=rt; var t=new Texture2D(W,H,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,W,H),0,0); t.Apply(); RenderTexture.active=old; File.WriteAllBytes($"Temp/shots/model_{id}_{tag}_{name}.png",t.EncodeToPNG()); cam.targetTexture=null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); }
}
