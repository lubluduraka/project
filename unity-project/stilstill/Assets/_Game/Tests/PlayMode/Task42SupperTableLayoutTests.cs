#if UNITY_EDITOR
using System.Linq;
using MistAndEcho.Shore;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MistAndEcho.Tests.PlayMode
{
    public sealed class Task42SupperTableLayoutTests
    {
        const string Path = "Assets/_Game/Prefabs/Props/PF_SupperTableLayout.prefab";
        GameObject instance;
        SupperTableLayout layout;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path);
            Assert.That(prefab, Is.Not.Null, Path);
            instance = Object.Instantiate(prefab);
            layout = instance.GetComponent<SupperTableLayout>();
            Assert.That(layout, Is.Not.Null);
        }

        [TearDown] public void TearDown()
        {
            if (instance) Object.DestroyImmediate(instance);
        }

        [Test] public void BothEpisodesUseFourUniqueLocalSockets()
        {
            var sockets = new[]{layout.WhiteMug,layout.BlueStripeMug,layout.SmallKnife,layout.GoodKnife};
            Assert.That(sockets.All(x => x && x.parent == layout.transform), Is.True);
            Assert.That(sockets.Distinct().Count(), Is.EqualTo(4));
            CollectionAssert.AreEqual(new[]{"WhiteMug_FishermanSide","BlueStripeMug_RyeSide",
                "Knife_Small","Knife_Good"}, sockets.Select(x=>x.name).ToArray());
            Assert.That(layout.WhiteMug.localPosition.z, Is.GreaterThan(.1f));
            Assert.That(layout.BlueStripeMug.localPosition.z, Is.LessThan(-.1f));
            Assert.That(instance.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(instance.GetComponentsInChildren<Renderer>(true), Is.Empty);
        }

        [Test] public void AtCabinTableReferenceKnivesMatchLastSettledPositions()
        {
            layout.transform.position = new Vector3(.95f,.82f,.55f);
            CheckPose(layout.SmallKnife,new Vector3(1.166f,.855f,.708f),187f);
            CheckPose(layout.GoodKnife,new Vector3(.806f,.855f,.259f),-4f);
            CheckPose(layout.WhiteMug,new Vector3(1.41f,.82f,.84f),0f);
            CheckPose(layout.BlueStripeMug,new Vector3(.58f,.82f,.25f),0f);
        }

        [Test] public void MovingRotatingOrReloadingTableRetainsRelativeArrangement()
        {
            var other = Object.Instantiate(instance);
            try
            {
                var copy = other.GetComponent<SupperTableLayout>();
                other.transform.SetPositionAndRotation(new Vector3(6,1,-2), Quaternion.Euler(0,117,0));
                var before = new[]{layout.WhiteMug,layout.BlueStripeMug,layout.SmallKnife,layout.GoodKnife};
                var after = new[]{copy.WhiteMug,copy.BlueStripeMug,copy.SmallKnife,copy.GoodKnife};
                for(int i=0;i<before.Length;i++)
                {
                    Assert.That(after[i], Is.Not.SameAs(before[i]));
                    Assert.That(Vector3.Distance(after[i].position,other.transform.TransformPoint(before[i].localPosition)), Is.LessThan(.0001f));
                    Assert.That(Quaternion.Angle(after[i].rotation,other.transform.rotation*before[i].localRotation), Is.LessThan(.05f));
                }
            }
            finally { Object.DestroyImmediate(other); }
        }

        static void CheckPose(Transform socket, Vector3 position, float yaw)
        {
            Assert.That(Vector3.Distance(socket.position,position), Is.LessThan(.0001f),socket.name);
            Assert.That(Quaternion.Angle(socket.rotation,Quaternion.Euler(0,yaw,0)), Is.LessThan(.05f),socket.name);
        }
    }
}
#endif