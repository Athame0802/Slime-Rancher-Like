using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    // A spread lives in the wedge between two paper surfaces. Its feet stay
    // on those surfaces and its raised parts fold toward their bisector.
    internal sealed class StoryFold : System.IDisposable
    {
        sealed class Panel
        {
            internal Transform card;
            internal Mesh mesh;
            internal Vector3[] flat, bent;
        }

        readonly Transform root;
        readonly List<Panel> cards = new();
        bool second;
        internal void BecomeFirst() => second = false;
        bool atRest;

        internal StoryFold(Transform root, Transform spread, bool second)
        {
            this.root = root;
            this.second = second;
            foreach (var filter in spread.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.mesh;
                mesh.MarkDynamic();
                cards.Add(new Panel
                {
                    card = filter.transform, mesh = mesh,
                    flat = mesh.vertices, bent = new Vector3[mesh.vertexCount]
                });
            }
        }

        // Integrate a circular arc of length r from the spine. The lower
        // corner leads the upper one. Both the ink and the tabs use this curve.
        internal static Vector3 Page(float r, float y, float turn, float curl)
        {
            float angle = turn * Mathf.PI;
            float bend = Mathf.Sin(angle) * .68f;
            float half = bend * r * .1f;
            float chord = half < .0001f ? r : r * Mathf.Sin(half) / half;
            float mid = angle + half - bend * (.5f + y * .08f);
            float edge = Mathf.Clamp01((r / 5 - .76f - (y + 3) / 6) * 4.2f);
            return new Vector3(chord * Mathf.Cos(mid), y,
                -chord * Mathf.Sin(mid) - curl * edge * edge * edge);
        }

        internal void Fold(float opening, float turn)
        {
            float aperture = second ? turn : opening - turn;
            if (aperture <= 0) { atRest = false; return; }
            if (atRest && aperture >= 1) return;
            float halfAngle = Mathf.PI * .5f * (second ? turn : opening + turn);
            Vector3 lift = new(Mathf.Cos(halfAngle), 0, -Mathf.Sin(halfAngle));
            Quaternion board = Quaternion.Euler(0, 180 * opening, 0);
            float extension = Mathf.Sin(aperture * Mathf.PI * .5f);

            foreach (var panel in cards)
            {
                if (!panel.card.gameObject.activeInHierarchy) continue;
                if (aperture >= 1) panel.mesh.vertices = panel.flat;
                else
                {
                    Matrix4x4 pose = root.worldToLocalMatrix * panel.card.localToWorldMatrix;
                    Matrix4x4 inverse = pose.inverse;
                    for (int i = 0; i < panel.flat.Length; i++)
                    {
                        var p = pose.MultiplyPoint3x4(panel.flat[i]);
                        bool left = p.x < 0;
                        float r = Mathf.Abs(p.x);
                        Vector3 foot = left == second ? Page(r, p.y, turn, 0)
                            : left ? board * new Vector3(r,p.y,0) : new Vector3(r,p.y,0);
                        // Fold the tab inward as well as down so tall trees
                        // cannot protrude through the outer edge of a shut book.
                        float height = -p.z * extension;
                        float tuck = Mathf.Abs(Mathf.Cos(aperture * Mathf.PI * .5f));
                        float inset = Mathf.Max(0, r + height * tuck - 4.95f);
                        if (inset > 0) foot -= new Vector3(foot.x,0,foot.z).normalized * inset;
                        panel.bent[i] = inverse.MultiplyPoint3x4(foot + lift * height);
                    }
                    panel.mesh.vertices = panel.bent;
                }
                panel.mesh.RecalculateNormals();
                panel.mesh.RecalculateBounds();
            }
            atRest = aperture >= 1;
        }

        public void Dispose()
        {
            foreach (var panel in cards) Object.Destroy(panel.mesh);
        }
    }
}
