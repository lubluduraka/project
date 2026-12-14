using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using MistAndEcho.Player;
using NUnit.Framework;
using System.Linq;
using V=UnityEngine.Vector3;

public class RyeProof
{
    Animator rig;
    ThirdPersonMover player;

    void Check(string state)
    {
        var clips=rig.GetCurrentAnimatorClipInfo(0);
        Debug.Log("LIVE "+state+" "+string.Join(" ",clips.Select(x=>x.clip.name+"="+x.weight))+" feet "+rig.GetBoneTransform(HumanBodyBones.LeftFoot).position+" "+rig.GetBoneTransform(HumanBodyBones.RightFoot).position+" y="+player.transform.position.y+" speed="+player.CurrentHorizontalSpeed);
        Assert.IsTrue(clips.Any(c=>c.clip.name.EndsWith("|"+state)&&c.weight>.45f),state);
        var smr=rig.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh=new Mesh();smr.BakeMesh(mesh);
        var verts=mesh.vertices.Select(v=>smr.transform.TransformPoint(v).y-player.transform.position.y).ToArray();
        Debug.Log("HEIGHT "+state+" "+verts.Min()+".."+verts.Max());
        Assert.IsTrue(verts.Max()>1.32f&&verts.Max()<2.2f);
        Assert.Greater(verts.Min(),-.1f);
        Object.Destroy(mesh);
        var c=Camera.main;
        var rt=RenderTexture.GetTemporary(1280,720,24);
        c.targetTexture=rt;c.Render();c.Render();RenderTexture.active=rt;
        var t=new Texture2D(1280,720,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1280,720),0,0);t.Apply();
        System.IO.File.WriteAllBytes("Logs/Rye"+state+".png",t.EncodeToPNG());c.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);Object.Destroy(t);
    }

    [UnityTest]
    public IEnumerator Clips()
    {
        yield return SceneManager.LoadSceneAsync("Zone_01_Shore");
        yield return null;
        player=Object.FindAnyObjectByType<ThirdPersonMover>();
        rig=player.GetComponentInChildren<Animator>();
        yield return new WaitForSeconds(.65f); Check("Idle");
        player.TriggerInteract();yield return new WaitForSeconds(.4f);Check("Interact");
        yield return new WaitForSeconds(.8f);
        player.SetMoveInput(Vector2.up);yield return new WaitForSeconds(.7f);Check("Walk");
        player.SetSprintHeld(true);yield return new WaitForSeconds(.52f);Check("Run");
        player.RequestJump();yield return new WaitForSeconds(.28f);Check("Jump");
        player.SetMoveInput(Vector2.zero);
        yield return new WaitForSeconds(1.4f);Assert.IsTrue(player.IsGrounded);Check("Idle");
        yield return new WaitForSeconds(.65f); Check("Idle");
        yield return new WaitForSeconds(.5f); Check("Idle");
    }
}