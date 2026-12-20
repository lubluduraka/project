using UnityEngine;

namespace MistAndEcho.Shore
{
    /// <summary>Shared, non-interactive prop sockets for the supper and epilogue B.
    /// Place the root at the centre of the tabletop, with +Z toward the fisherman.</summary>
    [DisallowMultipleComponent]
    public sealed class SupperTableLayout : MonoBehaviour
    {
        [SerializeField] Transform whiteMug;
        [SerializeField] Transform blueStripeMug;
        [SerializeField] Transform smallKnife;
        [SerializeField] Transform goodKnife;

        public Transform WhiteMug => whiteMug;
        public Transform BlueStripeMug => blueStripeMug;
        public Transform SmallKnife => smallKnife;
        public Transform GoodKnife => goodKnife;

        // A guide in Scene view only. Nothing here spawns a prop, edits the save, or
        // changes visibility in the running chapter.
#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            var matrix = Gizmos.matrix;
            var color = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(.52f, .52f, .45f);
            Gizmos.DrawWireCube(new Vector3(0f, -.04f, 0f), new Vector3(1.43f,.08f,.799f));
            DrawCup(whiteMug, new Color(.94f,.91f,.80f), "White mug / fisherman");
            DrawCup(blueStripeMug, new Color(.39f,.68f,.78f), "Blue stripe / Rye");
            DrawUtensil(smallKnife, new Color(.68f,.63f,.50f), "Small knife");
            DrawUtensil(goodKnife, new Color(.85f,.65f,.43f), "Good knife");
            Gizmos.matrix = matrix;
            Gizmos.color = color;
        }

        static void DrawCup(Transform socket, Color color, string label)
        {
            if (!socket) return;
            Gizmos.color = color;
            Gizmos.matrix = socket.localToWorldMatrix;
            for (int i = 0; i < 16; ++i)
            {
                float a = i * (Mathf.PI / 8), b = (i+1) * (Mathf.PI / 8);
                var p = new Vector3(Mathf.Cos(a)*.07f,.13f,Mathf.Sin(a)*.07f);
                var q = new Vector3(Mathf.Cos(b)*.07f,.13f,Mathf.Sin(b)*.07f);
                Gizmos.DrawLine(p,q);
                if (i % 4 == 0) Gizmos.DrawLine(p, new Vector3(p.x*.8f,0,p.z*.8f));
            }
            UnityEditor.Handles.Label(socket.TransformPoint(new Vector3(0,.15f,0)),label);
        }

        static void DrawUtensil(Transform socket, Color color, string label)
        {
            if (!socket) return;
            Gizmos.color = color;
            Gizmos.matrix = socket.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0,0,-.045f),new Vector3(.018f,.012f,.09f));
            Gizmos.DrawLine(Vector3.zero,new Vector3(0,0,.09f));
            UnityEditor.Handles.Label(socket.TransformPoint(new Vector3(0,.06f,0)),label);
        }
#endif
    }
}