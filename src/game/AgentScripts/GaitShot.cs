using System.IO; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using TypeO;
/// <summary>Side view of the hero's running steps at several mixes of the clips, with the real ground speed of each mix. Picture Temp/shots/gait.png  (ng.sh run GaitShot GaitShot.Go)</summary>
public static class GaitShot {
  public static string Go(){
    if(EditorApplication.isPlaying) return "stop Play first"; for(int i=0;i<EditorSceneManager.sceneCount;i++) if(EditorSceneManager.GetSceneAt(i).isDirty) return "ERROR: unsaved scene"; string was=EditorSceneManager.GetActiveScene().path,o=""; EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
    try{ var root=new GameObject("r").transform; var v=CharacterVisual.Attach(root,"Warden",1f,Color.gray); var a=v.Animator; a.cullingMode=AnimatorCullingMode.AlwaysAnimate; a.applyRootMotion=false; foreach(var s in v.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender=true; foreach(var t in v.GetComponentsInChildren<TrailRenderer>()) t.enabled=false;
      var cam=Camera.main; cam.fieldOfView=24; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=Color.gray; const int W=230,H=330,N=8; var mix=new[]{4.5f,5.2f,5.8f,6.4f,7f}; var sheet=new Texture2D(W*N,H*mix.Length,TextureFormat.RGB24,false); var rt=new RenderTexture(W,H,24){antiAliasing=4}; cam.targetTexture=rt; cam.transform.position=new Vector3(5.6f,1.1f,0); cam.transform.LookAt(new Vector3(0,.95f,0));
      for(int m=0;m<mix.Length;m++){ a.Rebind(); a.SetFloat("Speed",mix[m]); a.SetFloat("MoveRate",1); for(int i=0;i<60;i++) a.Update(1/60f); float len=a.GetCurrentAnimatorStateInfo(0).length; int S=96; float dt=len/S; var L=a.GetBoneTransform(HumanBodyBones.LeftFoot); var R=a.GetBoneTransform(HumanBodyBones.RightFoot); var lz=new float[S+1]; var ly=new float[S+1]; float lo=9,hi=-9,hip0=9,hip1=-9; int air=0;
        for(int i=0;i<=S;i++){ a.Update(dt); var p=L.position-root.position; lz[i]=p.z; ly[i]=p.y; lo=Mathf.Min(lo,p.z); hi=Mathf.Max(hi,p.z); float hy=a.GetBoneTransform(HumanBodyBones.Hips).position.y; hip0=Mathf.Min(hip0,hy); hip1=Mathf.Max(hip1,hy); if(i%(S/N)==0&&i<S){ cam.Render(); RenderTexture.active=rt; sheet.ReadPixels(new Rect(0,0,W,H),i/(S/N)*W,(mix.Length-1-m)*H); RenderTexture.active=null; } }
        float min=Mathf.Min(ly); float sum=0; int n=0; for(int i=0;i<S;i++) if(ly[i]<min+.035f){ sum+=(lz[i]-lz[i+1])/dt; n++; }
        o+=$"mix {mix[m]} cycle {len:F2}s ground speed {sum/Mathf.Max(1,n):F2} swing {hi-lo:F2} down {100*n/S}% hip {hip0:F2}-{hip1:F2}\n"; }
      sheet.Apply(); File.WriteAllBytes("Temp/shots/gait.png",sheet.EncodeToPNG()); cam.targetTexture=null; return o;
    } finally { if(was!="") EditorSceneManager.OpenScene(was); } }
}
