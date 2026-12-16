using UnityEngine;

namespace AutoJungle
{
    /// <summary>The floating mini-golf island: placement grid, markers and scenery that moves.</summary>
    public class Arena : MonoBehaviour
    {
        public const float Tile = BattleSim.CellSize, BenchZ = -7.45f;
        [SerializeField] Transform windmillBlades;
        [SerializeField] Transform[] floatingIslets;
        [SerializeField] SpriteRenderer selected;
        [Tooltip("One per board cell, row by row from the front, then one per bench place")] [SerializeField] SpriteRenderer[] markers;

        public static Vector3 SlotPos(int slot)
        {
            if (slot >= RunState.BenchBase) return new Vector3((slot - RunState.BenchBase - (RunState.BenchSize - 1) * .5f) * Tile, Floor, BenchZ);
            var p = BattleSim.CellPos(slot, 0); return new Vector3(p.x, Floor, p.y);
        }
        /// <summary>Height of the green on a scaled tile.</summary>
        public const float Floor = .095f;

        public static int SlotAt(Vector3 p)
        {
            if (Mathf.Abs(p.z - BenchZ) < Tile * .7f)
            {
                int b = Mathf.RoundToInt(p.x / Tile + (RunState.BenchSize - 1) * .5f);
                return b >= 0 && b < RunState.BenchSize ? RunState.BenchBase + b : -1;
            }
            int c = Mathf.RoundToInt(p.x / Tile + (BattleSim.Cols - 1) * .5f), r = Mathf.RoundToInt(-p.z / Tile - .5f);
            return c >= 0 && c < BattleSim.Cols && r >= 0 && r < BattleSim.Rows ? r * BattleSim.Cols + c : -1;
        }

        public void MarkSelected(Transform t)
        {
            selected.enabled = t; if (!t) return;
            selected.transform.position = new Vector3(t.position.x, Floor + .03f, t.position.z);
            selected.transform.localScale = Vector3.one * (1.75f + .08f * Mathf.Sin(Time.unscaledTime * 5));
        }

        public void ShowMarkers(bool on, int hover)
        {
            for (int i = 0; i < markers.Length; i++)
            {
                markers[i].enabled = on;
                bool h = i == (hover >= RunState.BenchBase ? hover - RunState.BenchBase + BattleSim.Cells : hover);
                var c = h ? Palette.Gold : Palette.Cream; c.a = h ? 1 : .45f; markers[i].color = c;
            }
        }

        void Update()
        {
            windmillBlades.Rotate(0, 0, 40 * Time.deltaTime, Space.Self);
            for (int i = 0; i < floatingIslets.Length; i++)
            {
                var p = floatingIslets[i].localPosition; p.y += Mathf.Cos(Time.time * .7f + i * 1.7f) * .12f * Time.deltaTime; floatingIslets[i].localPosition = p;
            }
        }
    }
}
