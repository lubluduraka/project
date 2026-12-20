using System.Collections;
using System.Linq;
using MistAndEcho.Player;
using MistAndEcho.PlayerVisuals;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class RyeProof
{
#if UNITY_EDITOR
    // The opening clip is only played on a fresh shore. A migrated save skips it.
    private MistAndEcho.Tests.PlayMode.TemporaryCheckpointSlot freshStart;

    [SetUp]
    public void StartWithEmptySlot() => freshStart = new MistAndEcho.Tests.PlayMode.TemporaryCheckpointSlot();

    [TearDown]
    public void RestoreSlot() => freshStart?.Dispose();
#endif

    Animator rig;
    ThirdPersonMover player;
    PlayerAnimationBridge bridge;

    void RenderShot(string fileName, Vector3? camPosOverride = null, Vector3? camLookOverride = null)
    {
        var c = Camera.main;
        var brain = c.GetComponent<CinemachineBrain>();
        bool brainWasEnabled = brain != null && brain.enabled;
        Vector3 oldPos = c.transform.position;
        Quaternion oldRot = c.transform.rotation;

        if (camPosOverride.HasValue && camLookOverride.HasValue)
        {
            if (brain != null)
                brain.enabled = false;
            c.transform.position = camPosOverride.Value;
            c.transform.LookAt(camLookOverride.Value);
        }

        var rt = RenderTexture.GetTemporary(960, 540, 24);
        c.targetTexture = rt;
        c.Render();
        c.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(960, 540, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        t.Apply();
        System.IO.File.WriteAllBytes(fileName, t.EncodeToPNG());
        c.targetTexture = null;
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(t);

        if (camPosOverride.HasValue && camLookOverride.HasValue)
        {
            c.transform.SetPositionAndRotation(oldPos, oldRot);
            if (brain != null)
                brain.enabled = brainWasEnabled;
        }
    }

    float[] SampleHeights(string state)
    {
        var smr = rig.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = new Mesh();
        smr.BakeMesh(mesh);
        var verts = mesh.vertices.Select(v => smr.transform.TransformPoint(v).y - player.transform.position.y).ToArray();
        Debug.Log("HEIGHT " + state + " " + verts.Min() + ".." + verts.Max());
        Object.Destroy(mesh);
        return verts;
    }

    void Check(string state, bool checkStandingHeight = true, string outputPngName = null, Vector3? camPosOverride = null, Vector3? camLookOverride = null)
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

        RenderShot(outputPngName ?? ("Logs/Rye" + state + ".png"), camPosOverride, camLookOverride);

        if (checkStandingHeight)
        {
            var verts = SampleHeights(state);
            Assert.IsTrue(verts.Max() > 1.25f && verts.Max() < 2.2f, $"{state} max height out of range: {verts.Max()}");
            Assert.Greater(verts.Min(), -.12f, $"{state} min height sunk below floor: {verts.Min()}");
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

        // 1. Opening shore wake-up sequence (lying -> pushing up -> standing Idle)
        yield return new WaitForSeconds(.45f);
        Vector3 p = player.transform.position;
        Vector3 fwd = player.transform.forward;
        Vector3 right = player.transform.right;
        Check("WakeUpShore", checkStandingHeight: false, "Logs/RyeWakeUpStart.png",
            p + right * 2.1f + fwd * 0.4f + Vector3.up * 0.75f,
            p + Vector3.up * 0.25f);
        var wakeVerts = SampleHeights("WakeUpShore_Start");
        Assert.Less(wakeVerts.Max(), 0.90f, "Rye should be lying low on the shore at start of WakeUpShore.");
        Assert.Greater(wakeVerts.Min(), -0.18f, "Rye should not sink through the beach during WakeUpShore.");

        yield return new WaitForSeconds(2.0f);
        Check("WakeUpShore", checkStandingHeight: false, "Logs/RyeWakeUpMid.png",
            p + right * 2.1f + fwd * 0.4f + Vector3.up * 0.95f,
            p + Vector3.up * 0.55f);

        yield return new WaitForSeconds(3.15f);
        Check("Idle");

        // Tight closeup of relaxed sculpted hands & forearms in Idle
        Transform rightHand = rig.GetBoneTransform(HumanBodyBones.RightHand);
        Vector3 handCenter = rightHand.position - Vector3.up * 0.05f;
        RenderShot("Logs/RyeHandsCloseup.png",
            handCenter + right * 0.42f + fwd * 0.26f + Vector3.up * 0.06f,
            handCenter);

        // 2. Per-interactable dedicated animations
        player.TriggerInteract();
        yield return new WaitForSeconds(.42f);
        Check("Interact");
        yield return new WaitForSeconds(.90f);

        bridge.TriggerPickupLow();
        yield return new WaitForSeconds(.52f);
        Check("PickupLow");
        yield return new WaitForSeconds(1.05f);

        // Hand IK contact proof + PickupMid side/OTS shot
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.transform.localScale = new Vector3(0.14f, 0.14f, 0.14f);
        Vector3 ikTarget = player.transform.position + fwd * 0.46f + right * 0.12f + Vector3.up * 0.94f;
        marker.transform.position = ikTarget;
        try
        {
            bridge.TriggerPickupMid(ikTarget);
            yield return new WaitForSeconds(.46f);
            float ikDist = Vector3.Distance(rightHand.position, ikTarget);
            Debug.Log($"HAND_IK_PROOF weight={bridge.ActiveHandIKWeight:F2} dist={ikDist:F3}m target={ikTarget} hand={rightHand.position}");
            Assert.Greater(bridge.ActiveHandIKWeight, 0.70f, "Hand IK weight should peak during reach.");
            Assert.Less(ikDist, 0.18f, $"RightHand must reach Hand IK target closely (dist={ikDist:F3}m).");
            Check("PickupMid", true, "Logs/RyeHandIKContact.png",
                player.transform.position + right * 1.45f + fwd * 0.45f + Vector3.up * 1.25f,
                ikTarget);
        }
        finally
        {
            Object.Destroy(marker);
        }
        yield return new WaitForSeconds(.95f);

        bridge.TriggerReadNote();
        yield return new WaitForSeconds(.40f);
        Check("ReadNote");
        yield return new WaitForSeconds(.95f);

        bridge.TriggerTalkListen();
        yield return new WaitForSeconds(.60f);
        Check("TalkListen", true, "Logs/RyeTalkListen.png",
            player.transform.position + right * 1.3f + fwd * 1.5f + Vector3.up * 1.35f,
            player.transform.position + Vector3.up * 1.1f);
        yield return new WaitForSeconds(1.55f);

        bridge.TriggerUnlockDoor();
        yield return new WaitForSeconds(.52f);
        Check("UnlockDoor");
        yield return new WaitForSeconds(1.1f);

        bridge.TriggerOperatePuzzle();
        yield return new WaitForSeconds(.58f);
        Check("OperatePuzzle", true, "Logs/RyeOperatePuzzle.png",
            player.transform.position + right * 1.35f + fwd * 0.75f + Vector3.up * 1.25f,
            player.transform.position + fwd * 0.45f + Vector3.up * 0.90f);
        yield return new WaitForSeconds(1.25f);

        bridge.SetInspecting(true);
        yield return new WaitForSeconds(.42f);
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
