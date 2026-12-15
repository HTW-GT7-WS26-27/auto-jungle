using UnityEngine;

namespace AutoJungle
{
    /// <summary>Builds the floating mini-golf island, its scenery and the placement markers.</summary>
    public class Arena : MonoBehaviour
    {
        public const float Tile = BattleSim.CellSize, BenchZ = -7.45f;
        AssetCatalog catalog; Transform blades; readonly System.Collections.Generic.List<Transform> floaters = new System.Collections.Generic.List<Transform>();
        SpriteRenderer selected;
        readonly SpriteRenderer[] markers = new SpriteRenderer[BattleSim.Cells + RunState.BenchSize];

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

        Transform Put(string model, Vector3 pos, float yaw = 0, float scale = Tile, Transform parent = null)
        {
            var t = Instantiate(catalog.Model(model), parent ? parent : transform).transform;
            t.localPosition = pos; t.localRotation = Quaternion.Euler(0, yaw, 0); t.localScale = Vector3.one * scale;
            return t;
        }

        Transform Islet(Vector3 pos)
        {
            var t = new GameObject("Islet").transform; t.SetParent(transform, false); t.localPosition = pos; floaters.Add(t); return t;
        }

        public void Init(AssetCatalog c)
        {
            catalog = c;
            // Main green: 6x6 playable tiles inside a walled border ring.
            for (int x = 0; x < 8; x++)
                for (int z = 0; z < 8; z++)
                {
                    bool ex = x == 0 || x == 7, ez = z == 0 || z == 7;
                    var p = new Vector3((x - 3.5f) * Tile, 0, (z - 3.5f) * Tile);
                    if (ex && ez) Put("corner", p, x == 0 ? (z == 0 ? CornerYaw + 270 : CornerYaw) : (z == 0 ? CornerYaw + 180 : CornerYaw + 90));
                    else if (ex) Put("side", p, x == 0 ? SideYaw : SideYaw + 180);
                    else if (ez) Put("side", p, z == 0 ? SideYaw + 270 : SideYaw + 90);
                    else Put("open", p);
                }
            Under(transform, Vector3.zero, 8, 8);
            // Bench: a separate lane in front.
            for (int i = 0; i < RunState.BenchSize; i++)
                Put(i == 0 || i == RunState.BenchSize - 1 ? "end" : "straight", new Vector3((i - 3) * Tile, 0, BenchZ), i == 0 ? EndYaw : i == RunState.BenchSize - 1 ? EndYaw + 180 : 90);
            Under(transform, new Vector3(0, 0, BenchZ), RunState.BenchSize, 1);

            foreach (float x in new[] { -5.25f, 5.25f })
            {
                Put("flag-large-blue", new Vector3(x, Floor, -5.2f), 0, 1.7f); Put("flag-large-red", new Vector3(x, Floor, 5.2f), 0, 1.7f);
            }
            Put("structure-gate-building", new Vector3(0, .1f, 7.6f), 0, 3f); Under(transform, new Vector3(0, 0, 7.6f), 3, 2);
            Put("flag-red", new Vector3(-1.9f, .1f, 7.2f), 0, 1.9f); Put("flag-red", new Vector3(1.9f, .1f, 7.2f), 0, 1.9f);

            var mill = Islet(new Vector3(-10.5f, -1.2f, 4.5f)); Under(mill, Vector3.zero, 3, 3); Green(mill);
            var m = Put("structure-windmill", new Vector3(0, .1f, 0), 155, 3.4f, mill); blades = m.Find("blades");
            Put("flag-green", new Vector3(1.4f, .1f, -1.3f), 0, 1.4f, mill);
            var fort = Islet(new Vector3(10.6f, -.8f, 5f)); Under(fort, Vector3.zero, 3, 3); Green(fort);
            Put("structure-gate-building", new Vector3(0, .1f, .3f), 200, 2.6f, fort); Put("flag-blue", new Vector3(-1.4f, .1f, -1.3f), 0, 1.4f, fort);
            var l = Islet(new Vector3(-10.8f, -2f, -3.6f)); Under(l, Vector3.zero, 2, 2); 
            for (int i = 0; i < 4; i++) Put(i == 1 ? "hole-open" : i == 2 ? "bump" : "open", new Vector3((i % 2 - .5f) * Tile, 0, (i / 2 - .5f) * Tile), 0, Tile, l);
            Put("flag-red", new Vector3(.75f, .1f, -.75f), 0, 1.5f, l); Put("ball-blue", new Vector3(-.6f, .1f, -.7f), 0, 2.4f, l);
            var r = Islet(new Vector3(11f, -1.7f, -2.6f)); Under(r, Vector3.zero, 2, 2);
            Put("round-corner-a", new Vector3(-.75f, 0, .75f), 0, Tile, r); Put("hill-round", new Vector3(.75f, 0, .75f), 0, Tile, r);
            Put("obstacle-diamond", new Vector3(-.75f, 0, -.75f), 0, Tile, r); Put("open", new Vector3(.75f, 0, -.75f), 0, Tile, r);
            Put("club-red", new Vector3(.8f, .1f, -.8f), 30, 2.2f, r); Put("ball-red", new Vector3(.3f, .1f, -1f), 0, 2.4f, r);

            selected = Marker(); selected.color = Palette.Gold; selected.transform.rotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < markers.Length; i++)
            {
                var s = Marker();
                s.transform.SetPositionAndRotation(SlotPos(i < BattleSim.Cells ? i : RunState.BenchBase + i - BattleSim.Cells) + Vector3.up * .02f, Quaternion.Euler(90, 0, 0));
                s.transform.localScale = Vector3.one * 1.25f; markers[i] = s;
            }
            ShowMarkers(false, -1);
        }

        SpriteRenderer Marker()
        {
            var s = new GameObject("Marker").AddComponent<SpriteRenderer>(); s.transform.SetParent(transform, false);
            s.sprite = Effects.RingSprite; s.sharedMaterial = catalog.SpriteMaterial; return s;
        }

        public void MarkSelected(Transform t)
        {
            selected.enabled = t; if (!t) return;
            selected.transform.position = new Vector3(t.position.x, Floor + .03f, t.position.z);
            selected.transform.localScale = Vector3.one * (1.75f + .08f * Mathf.Sin(Time.unscaledTime * 5));
        }

        const float CornerYaw = 0, SideYaw = 0, EndYaw = 270;

        void Green(Transform parent)
        {
            for (int i = 0; i < 9; i++) Put("open", new Vector3((i % 3 - 1) * Tile, 0, (i / 3 - 1) * Tile), 0, Tile, parent);
        }

        /// <summary>Clay underside that makes a platform read as a thick floating island.</summary>
        void Under(Transform parent, Vector3 centre, int w, int d)
        {
            for (int layer = 0; layer < 2; layer++)
            {
                float inset = 1 - layer * .16f;
                var t = Put("block", centre + Vector3.down * (layer == 0 ? .9f : 1.9f), 0, 1, parent);
                t.localScale = new Vector3(w * Tile * inset, 6f + layer, d * Tile * inset);
            }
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
            if (blades) blades.Rotate(0, 0, 40 * Time.deltaTime, Space.Self);
            for (int i = 0; i < floaters.Count; i++)
            {
                var p = floaters[i].localPosition; p.y += Mathf.Cos(Time.time * .7f + i * 1.7f) * .12f * Time.deltaTime; floaters[i].localPosition = p;
            }
        }
    }
}
