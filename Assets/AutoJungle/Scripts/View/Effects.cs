using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Pooled particles, shockwave rings and golf-ball projectiles.</summary>
    public class Effects : MonoBehaviour
    {
        class Ring { public SpriteRenderer R; public float T = 1, Life, Size; public Color C; }
        class Ball { public Transform T; public GameObject Prefab; public Vector3 From; public AnimalView To; public float Age, Life = -1, Arc; }

        [SerializeField] ParticleSystem burst;
        [SerializeField] SpriteRenderer ringPrefab;
        [SerializeField] GameObject blueBall, greenBall, redBall;
        readonly List<Ring> rings = new List<Ring>();
        readonly List<Ball> balls = new List<Ball>();

        public void Burst(Vector3 at, Color color, int count = 10, float speed = 3.2f, float size = .24f, float life = .55f)
        {
            for (int i = 0; i < count; i++)
            {
                var dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) + .35f;
                burst.Emit(new ParticleSystem.EmitParams
                {
                    position = at + Random.insideUnitSphere * .2f, velocity = dir * (speed * Random.Range(.5f, 1.2f)),
                    startColor = Color.Lerp(color, Color.Lerp(color, Palette.Cream, .6f), Random.value),
                    startSize = size * Random.Range(.6f, 1.3f), startLifetime = life * Random.Range(.7f, 1.3f)
                }, 1);
            }
        }

        public void Confetti(Vector3 at)
        {
            foreach (var c in new[] { Palette.Gold, Palette.Red, Palette.Blue, Palette.Grass }) Burst(at, c, 14, 7f, .26f, 1.2f);
        }

        public void Shockwave(Vector3 at, float radius, Color color, float life = .45f)
        {
            var r = rings.Find(x => x.T >= 1);
            if (r == null)
            { r = new Ring { R = Instantiate(ringPrefab, transform) }; rings.Add(r); }
            r.T = 0; r.Life = life; r.Size = radius * 2; r.C = color; r.R.gameObject.SetActive(true);
            at.y = .16f; r.R.transform.position = at; r.R.transform.localScale = Vector3.zero;
        }

        public void Shoot(Vector3 from, AnimalView to, float life, bool enemy, bool mystic)
        {
            var prefab = enemy ? redBall : mystic ? greenBall : blueBall;
            var b = balls.Find(x => x.Life < 0 && x.Prefab == prefab);
            if (b == null) { b = new Ball { Prefab = prefab, T = Instantiate(prefab, transform).transform }; balls.Add(b); }
            b.From = from; b.To = to; b.Age = 0; b.Life = Mathf.Max(.05f, life); b.Arc = .25f + life; b.T.position = from; b.T.gameObject.SetActive(true);
        }

        readonly List<SpriteRenderer> zoneRings = new List<SpriteRenderer>();

        /// <summary>Draws the zones of the battle under way as pulsing rings on the ground. Null hides them all.</summary>
        public void ShowZones(List<Zone> zones)
        {
            int n = zones?.Count ?? 0;
            while (zoneRings.Count < n) { var r = Instantiate(ringPrefab, transform); r.name = "Zone"; zoneRings.Add(r); }
            for (int i = 0; i < zoneRings.Count; i++)
            {
                var r = zoneRings[i]; bool on = i < n; if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on);
                if (!on) continue;
                var z = zones[i];
                var c = z.Kind == "stink" ? Palette.Poison : z.Kind == "mud" ? Palette.Hex(0x8B6A4A) : Palette.Blue;
                c.a = Mathf.Clamp01(z.T * 2) * (.55f + .2f * Mathf.Sin(Time.time * 6 + i));
                r.color = c; r.transform.position = new Vector3(z.Pos.x, .14f, z.Pos.y);
                r.transform.localScale = Vector3.one * (z.Radius * 2 * (1 + .04f * Mathf.Sin(Time.time * 3 + i)));
            }
        }

        public void Clear()
        {
            foreach (var b in balls) { b.Life = -1; b.T.gameObject.SetActive(false); }
        }

        void Update()
        {
            foreach (var r in rings)
            {
                if (r.T >= 1) continue;
                r.T += Time.deltaTime / r.Life;
                float e = 1 - Mathf.Pow(1 - Mathf.Clamp01(r.T), 3);
                r.R.transform.localScale = Vector3.one * (r.Size * e);
                var c = r.C; c.a = 1 - Mathf.Clamp01(r.T); r.R.color = c;
                if (r.T >= 1) r.R.gameObject.SetActive(false);
            }
            foreach (var b in balls)
            {
                if (b.Life < 0) continue;
                b.Age += Time.deltaTime; float t = b.Age / b.Life;
                if (t >= 1 || !b.To) { b.Life = -1; b.T.gameObject.SetActive(false); continue; }
                b.T.position = Vector3.Lerp(b.From, b.To.Centre, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * b.Arc);
            }
        }
    }
}
