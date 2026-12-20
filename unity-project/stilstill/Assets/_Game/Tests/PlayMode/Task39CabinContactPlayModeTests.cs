#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MistAndEcho.Core;
using MistAndEcho.Shore;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task39CabinContactPlayModeTests
    {
        [Test]
        public void Closeups_RetainGripClearanceAndSolidBladeProfiles()
        {
            var root = new GameObject("Closeup geometry test");
            try
            {
                var state = new GameStateManager { currentScene = SceneLoader.Shore };
                state.Solve(StoryFactIds.Rescued);
                root.AddComponent<CabinPreview>().Build(state, "ru");
                root.SendMessage("StartEvening");
                root.SendMessage("PrepareBoat");
                var filters = root.GetComponentsInChildren<MeshFilter>(true);
                foreach (var name in new[] {"PrintGrip", "FlintGrip"})
                {
                    var hand = filters.Single(f => f.sharedMesh && f.sharedMesh.name == name).sharedMesh;
                    Assert.AreEqual(hand.vertexCount, hand.uv.Length);
                    Assert.IsTrue(hand.normals.All(n => Mathf.Abs(n.sqrMagnitude - 1) < .01f));
                    if (name == "FlintGrip")
                    {
                        var vertices = hand.vertices;
                        var normals = hand.normals;
                        var uv = hand.uv;
                        var thumbnail = Enumerable.Range(0, vertices.Length)
                            .Where(i => vertices[i].y > .045f && uv[i].y > .46f).ToArray();
                        Assert.IsNotEmpty(thumbnail, "Missing thumbnail");
                        foreach (int i in thumbnail)
                            Assert.Greater(Vector3.Dot(normals[i], new Vector3(-.6f,.8f,0)), .6f,
                                "Thumbnail must face away from the wheel, not toward the camera");
                    }
                }
                var palms = filters.Where(f => f.sharedMesh && f.sharedMesh.name == "Hand • phalanges").ToArray();
                Assert.IsNotEmpty(palms);
                foreach (var palm in palms)
                {
                    var skin = palm.sharedMesh;
                    Assert.AreEqual(skin.vertexCount, skin.uv.Length, "Skin shading must follow every pose");
                    Assert.Greater(skin.GetIndexCount(1), 0u, "Missing nails");
                }
                Assert.Greater(root.transform.Find("Bowl").GetComponent<MeshFilter>().sharedMesh.vertexCount, 300);
                Assert.IsNotNull(root.transform.Find("Enamel mug/Curved handle"));
                foreach (var path in new[] {"Enamel mug/Enamel body/Tea", "Bowl/Water"})
                {
                    var liquid = root.transform.Find(path).GetComponent<MeshFilter>().sharedMesh;
                    var normals = liquid.normals;
                    Assert.Greater(normals[normals.Length-1].y,.99f, path + " surface must face up");
                }
                var wheel = filters.SingleOrDefault(f => f.name == "Flint wheel");
                Assert.IsNotNull(wheel, "The animated root needs a solid roller");
                // The windscreen should reach the wick but stay clear of the roller teeth.
                var guard = wheel.transform.parent.Find("Windshield");
                Assert.IsNotNull(guard, "Missing pierced windscreen");
                var shield = guard.GetComponent<MeshFilter>().sharedMesh.bounds;
                shield.center += guard.localPosition;
                Assert.Greater(shield.max.y, wheel.transform.localPosition.y);
                Assert.Greater(shield.min.x, wheel.transform.localPosition.x + .00566f,
                    "The wheel must face the thumb, not the lid hinge");
                var grip = wheel.transform.parent.Find("Flint grip").GetComponent<MeshFilter>().sharedMesh;
                // Inside the rounded 37 x 40 x 15 mm reservoir, excluding the bevels.
                var reservoir=new Bounds(new Vector3(-.016f,.020f,0),new Vector3(.0368f,.033f,.008f));
                var pose = new System.Collections.Generic.List<Vector3>();
                var direct=typeof(CabinPreview).GetMethod("DirectBoat",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                var lid=wheel.transform.parent.Find("Lid pivot");
                Assert.IsNotNull(lid,"The lid must open independently of the reservoir");
                var cover=lid.GetComponentInChildren<MeshRenderer>();
                Assert.IsNotNull(cover,"The hinge must carry the enamel lid");
                int padVertex=-1;
                Vector3 touch=default;
                for (int step=0;step<=45;step++)
                {
                    float time=step/45f;
                    direct.Invoke(root.GetComponent<CabinPreview>(),new object[]{3,time});
                    grip.GetVertices(pose);
                    var frame=wheel.transform.parent;
                    if(step==0)
                    {
                        Assert.True(cover.bounds.Contains(wheel.transform.position),"The lid must start closed over the roller");
                        var eye=root.GetComponentInChildren<Camera>(true);
                        var tip=pose.OrderByDescending(v=>v.y).First();
                        Assert.Greater(eye.WorldToViewportPoint(frame.TransformPoint(tip)).x,
                            eye.WorldToViewportPoint(frame.TransformPoint(shield.center)).x,"Thumb must start on the right");
                    }
                    if(time>=.55f)
                    {
                        Assert.False(cover.bounds.Contains(wheel.transform.position),"The lid must clear the roller before the strike");
                        Assert.Greater(frame.InverseTransformPoint(cover.bounds.center).x,.01f,"Lid must swing away from the thumb");
                    }
                    Assert.False(pose.Any(v=>shield.Contains(v)),"Thumb intersected the windshield at "+time);
                    Assert.False(pose.Any(v=>reservoir.Contains(v)),"Palm inside the enamel case at "+time);
                    // Measure against the toothed barrel, not its axle or the guard beside it.
                    var axle=wheel.transform.localPosition;
                    float nearest=float.PositiveInfinity;
                    foreach (var v in pose)
                    {
                        var d=v-axle;
                        if (Mathf.Abs(d.z)>.00545f) continue;
                        nearest=Mathf.Min(nearest,d.x*d.x+d.y*d.y);
                    }
                    Assert.Greater(Mathf.Sqrt(nearest),.0051f,"Thumb inside roller at "+time);
                    if(time>=.57f && time<=.735f)
                    {
                        Assert.Less(Mathf.Sqrt(nearest),.0066f,"Thumb missed the rolling steel at "+time);
                        if(step==26)
                        {
                            padVertex=pose.FindIndex(v=>Mathf.Abs(v.z-axle.z)<=.00545f &&
                                new Vector2(v.x-axle.x,v.y-axle.y).magnitude<.006f);
                            Assert.GreaterOrEqual(padVertex,0);
                            touch=pose[padVertex];
                        }
                        if(step==33)
                        {
                            Assert.Less(pose[padVertex].y,touch.y-.008f,"Thumb should sweep down the exposed side");
                            Assert.Less(pose[padVertex].x,axle.x-.005f);
                        }
                    }
                }
                Assert.Greater(root.transform.Find("Iron cooking pot/Cast iron").GetComponent<MeshFilter>().sharedMesh.vertexCount, 900);
                var radius = wheel.sharedMesh.vertices.Max(p => new Vector2(p.x,p.y).magnitude);
                Assert.That(radius, Is.InRange(.0054f,.00566f));
                var rim = root.transform.Find("Enamel mug/Enamel stripe").GetComponent<MeshFilter>();
                foreach (var v in rim.sharedMesh.vertices)
                {
                    var p = rim.transform.parent.InverseTransformPoint(rim.transform.TransformPoint(v));
                    Assert.That(new Vector2(p.x-.03696f,p.z).magnitude, Is.InRange(.064f,.081f));
                }
                var blades = filters.Where(f => f.name == "Steel" && f.sharedMesh.name == "Ground blade")
                    .Select(f => f.sharedMesh).OrderBy(m => m.bounds.size.x).ToArray();
                Assert.AreEqual(2, blades.Length);
                for (int i=0; i<2; i++)
                {
                    var blade = blades[i];
                    Assert.AreEqual(i == 0 ? .129f : .159f, blade.bounds.max.x, .00001f);
                    Assert.Greater(blade.bounds.size.y, .001f);
                    Assert.IsTrue(blade.normals.Any(n => n.y > .9f));
                    Assert.IsTrue(blade.normals.Any(n => n.y < -.9f));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [UnityTest]
        public IEnumerator MoveChair_SetDownMug_LiftWithBothHands()
        {
            var root = new GameObject("Bedside contact test");
            var previous = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f/60;
                var state = new GameStateManager { currentScene = SceneLoader.Shore };
                state.Solve(StoryFactIds.Rescued);
                root.AddComponent<CabinPreview>().Build(state, "ru");
                var sequence = root.GetComponent<CabinSequence>();
                for (int i=0; i<3; i++) sequence.Tick(4);
                for (int i=0; i<4; i++) sequence.Advance();
                yield return null;
                var chair = root.transform.Find("Chair");
                var cup = root.transform.Find("Enamel mug");
                var arms = root.transform.Find("Rye • hold the cup");
                var right = root.GetComponentsInChildren<Transform>().Single(x=>x.name=="Fisherman • right hand");
                var left = right.parent.Find("Fisherman • left hand");
                var slats = chair.GetComponentsInChildren<MeshRenderer>();
                var meshes = right.parent.GetComponentsInChildren<MeshFilter>()
                    .Concat(arms.GetComponentsInChildren<MeshFilter>(true)).ToArray();
                var seat = chair.Find("Seat").GetComponent<Renderer>();
                float start = chair.position.x;
                var vertices = new System.Collections.Generic.List<Vector3>();
                var contacts = new System.Collections.Generic.List<string>();
                foreach (string line in new[] {"ship","bow","swallow"})
                {
                    Assert.AreEqual(line,sequence.Line);
                    Assert.Less(sequence.Elapsed,.1f,"Each new line must start its own animation");
                    float overlap = 0;
                    string hit = null;
                    while (sequence.Elapsed<3.25f)
                    {
                        if (line=="ship")
                        {
                            var contact = chair.Find("Rail").GetComponent<Renderer>().bounds;
                            Assert.Less(contact.SqrDistance(right.position),.029f*.029f);
                        }
                        if (line=="ship" || line=="bow" && sequence.Elapsed<1.53f)
                        {
                            var handle = cup.TransformPoint(new Vector3(-.09652f,.09124f,0));
                            Assert.Less(Vector3.Distance(left.position,handle),.035f);
                        }
                        // A quarter turn places the chair slats parallel to the world axes.
                        foreach (var board in slats)
                        {
                            var wood = board.bounds;
                            foreach (var filter in meshes)
                            {
                                if (!filter.gameObject.activeInHierarchy ||
                                    !wood.Intersects(filter.GetComponent<Renderer>().bounds)) continue;
                                filter.sharedMesh.GetVertices(vertices);
                                var matrix = filter.transform.localToWorldMatrix;
                                foreach (var vertex in vertices)
                                {
                                    var p = matrix.MultiplyPoint3x4(vertex);
                                    var d = p-wood.center;
                                    float penetration = Mathf.Min(wood.extents.x-Mathf.Abs(d.x),
                                        Mathf.Min(wood.extents.y-Mathf.Abs(d.y),wood.extents.z-Mathf.Abs(d.z)));
                                    if (penetration<=overlap) continue;
                                    overlap = penetration;
                                    hit = $"{line} {sequence.Elapsed:F3} {filter.transform.parent.name}/{filter.name} in {board.name} at {p:F4}";
                                }
                            }
                        }
                        Assert.GreaterOrEqual(cup.position.y,seat.bounds.max.y-.001f);
                        if (line=="swallow" && sequence.Elapsed>.61f)
                        {
                            Assert.True(arms.gameObject.activeSelf);
                            foreach (string name in new[] {"Palm L","Palm R"})
                            {
                                var palm = arms.Find(name);
                                var offset = cup.InverseTransformPoint(palm.position) - new Vector3(.03696f,0,0);
                                Assert.That(Mathf.Abs(offset.z),Is.EqualTo(.092f).Within(.001f));
                            }
                        }
                        yield return null;
                    }
                    if (overlap>.0015f) contacts.Add($"{hit} by {overlap*1000:F1} mm");
                    if (line=="ship") Assert.Greater(chair.position.x-start,.3f);
                    if (line=="bow") Assert.That(cup.position.y,Is.EqualTo(seat.bounds.max.y).Within(.001f));
                    if (line=="swallow") Assert.Greater(cup.position.y,seat.bounds.max.y+.14f);
                    sequence.Advance();
                    yield return null;
                }
                Assert.IsEmpty(contacts, string.Join("\n",contacts));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Time.captureDeltaTime=previous;
            }
        }
    }
}
#endif
