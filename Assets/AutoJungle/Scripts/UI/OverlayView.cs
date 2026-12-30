using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Health bars and floating numbers that follow things in the scene.</summary>
    public class OverlayView : MonoBehaviour
    {
        [SerializeField] HealthBar barPrefab;
        [SerializeField] FloatingNumber numberPrefab;
        [SerializeField] Transform bars, numbers;
        [Tooltip("Bond lines between animals, drawn under the health bars")] [SerializeField] BondLink linkPrefab;
        [SerializeField] Transform links;
        List<(AnimalView A, AnimalView B, BondDef Def, bool Enemy)> bonds;
        readonly List<BondLink> linkPool = new List<BondLink>();
        [SerializeField] Camera cam;
        readonly Dictionary<AnimalView, HealthBar> live = new Dictionary<AnimalView, HealthBar>();
        readonly List<FloatingNumber> pool = new List<FloatingNumber>();

        /// <summary>A scene point in this panel's units, measured from its bottom left corner.</summary>
        public Vector2 ToPanel(Vector3 at) => Vector2.Scale(cam.WorldToViewportPoint(at), ((RectTransform)transform).rect.size);

        public void AddBar(AnimalView v, bool enemy) { var b = Instantiate(barPrefab, bars); b.SetSide(enemy); b.gameObject.SetActive(false); live[v] = b; }
        public void RemoveBar(AnimalView v) { if (live.Remove(v, out var b)) Destroy(b.gameObject); }

        public void ShowBonds(List<(AnimalView A, AnimalView B, BondDef Def, bool Enemy)> list) => bonds = list;

        void TickBonds()
        {
            int n = 0;
            if (bonds != null)
                foreach (var (a, b, def, enemy) in bonds)
                {
                    // A bond may break while one end is carried, so hide it until the animal is put down.
                    if (!a || !b || a.Dragging || b.Dragging || !a.gameObject.activeSelf || !b.gameObject.activeSelf) continue;
                    if (n == linkPool.Count) linkPool.Add(Instantiate(linkPrefab, links));
                    var l = linkPool[n++]; l.gameObject.SetActive(true);
                    l.Set(ToPanel(a.transform.position + Vector3.up * .15f), ToPanel(b.transform.position + Vector3.up * .15f), def, enemy);
                }
            for (int i = n; i < linkPool.Count; i++) if (linkPool[i].gameObject.activeSelf) linkPool[i].gameObject.SetActive(false);
        }

        public void Number(Vector3 at, string s, Color c, float size)
        {
            var n = pool.Find(x => x.Free);
            if (!n) { n = Instantiate(numberPrefab, numbers); pool.Add(n); }
            n.Show(at + Vector3.up * .5f, s, c, size);
        }

        /// <summary>Call after the camera has moved.</summary>
        public void Tick(float dt)
        {
            TickBonds();
            foreach (var (v, b) in live)
            {
                bool on = v && v.gameObject.activeSelf && (v.Unit == null || v.Unit.Alive);
                if (b.gameObject.activeSelf != on) b.gameObject.SetActive(on);
                if (!on) continue;
                ((RectTransform)b.transform).anchoredPosition = ToPanel(v.transform.position + Vector3.up * (v.Height + (v.Dragging ? .5f : 0)));
                b.Show(v.Spec.Def.Summon ? 0 : v.Spec.Star, v.Spec.Train, v.Unit, v.Spec.Def.Mythic);
            }
            foreach (var n in pool) if (!n.Free) n.Tick(dt, this);
        }
    }
}
