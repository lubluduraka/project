using System.Collections;
using System.Linq;
using MistAndEcho.Player;
using MistAndEcho.PlayerVisuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class RyeProof
{
    Animator rig;
    ThirdPersonMover player;
    PlayerAnimationBridge bridge;

    void Check(string state, bool checkHeight = true)
    {
        var clips = rig.GetCurrentAnimatorClipInfo(0);
        if (clips.Length == 0 || !clips.Any(c => c.clip.name.EndsWith("|" + state) && c.weight > .45f))
        {
            var next = rig.GetNextAnimatorClipInfo(0);
            if (next.Any(c => c.clip.name.EndsWith("|" + state) && c.weight > .35f))
                clips = next;
        }
        Debug.Log("LIVE " + state + " " + string.Join(" ", clips.Select(x => x.clip.name + "=" + x.weight)) +
                  " y=" + player.transform.position.y + " speed=" + player.CurrentHorizontalSpeed);
        Assert.IsTrue(clips.Any(c => c.clip.name.EndsWith("|" + state) && c.weight > .35f), state);

        var c = Camera.main;
        var rt = RenderTexture.GetTemporary(960, 540, 24);
        c.targetTexture = rt;
        c.Render();
        c.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(960, 540, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        t.Apply();
        System.IO.File.WriteAllBytes("Logs/Rye" + state + ".png", t.EncodeToPNG());
        c.targetTexture = null;
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(t);

        if (checkHeight)
        {
            var smr = rig.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = new Mesh();
            smr.BakeMesh(mesh);
            var verts = mesh.vertices.Select(v => smr.transform.TransformPoint(v).y - player.transform.position.y).ToArray();
            Debug.Log("HEIGHT " + state + " " + verts.Min() + ".." + verts.Max());
            Assert.IsTrue(verts.Max() > 1.25f && verts.Max() < 2.2f);
            Assert.Greater(verts.Min(), -.1f);
            Object.Destroy(mesh);
        }
    }

    [UnityTest]
    public IEnumerator Clips()
    {
        yield return SceneManager.LoadSceneAsync("Zone_01_Shore");
        yield return null;
        player = Object.FindAnyObjectByType<ThirdPersonMover>();
        bridge = player.GetComponent<PlayerAnimationBridge>();
        rig = player.GetComponentInChildren<Animator>();

        yield return new WaitForSeconds(.45f);
        Check("Idle");

        player.TriggerInteract();
        yield return new WaitForSeconds(.42f);
        Check("Interact");
        yield return new WaitForSeconds(.95f);

        bridge.TriggerPickupLow();
        yield return new WaitForSeconds(.52f);
        Check("PickupLow");
        yield return new WaitForSeconds(1.1f);

        bridge.SetInspecting(true);
        yield return new WaitForSeconds(.40f);
        Check("Inspect");
        bridge.SetInspecting(false);
        yield return new WaitForSeconds(.35f);

        bridge.TriggerMemoryFlash();
        yield return new WaitForSeconds(.40f);
        Check("MemoryFlash");
        yield return new WaitForSeconds(.95f);

        player.SetMoveInput(Vector2.up);
        yield return new WaitForSeconds(.85f);
        Check("Walk");

        player.SetSprintHeld(true);
        yield return new WaitForSeconds(.85f);
        Check("Run");

        float yBefore = player.transform.position.y;
        player.RequestJump();
        yield return new WaitForSeconds(.15f);
        Assert.Less(player.transform.position.y - yBefore, 0.05f, "Jump must stay disabled.");

        player.SetSprintHeld(false);
        player.SetMoveInput(Vector2.zero);
        yield return new WaitForSeconds(1.1f);
        Assert.IsTrue(player.IsGrounded);
        Check("Idle");
    }
}
