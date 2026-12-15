using System.Collections.Generic;
using UnityEngine;

namespace AutoJungle
{
    /// <summary>Pooled particles, shockwave rings and golf-ball projectiles.</summary>
    public class Effects : MonoBehaviour
    {
        class Ring { public SpriteRenderer R; public float T = 1, Life, Size; public Color C; }
        class Ball { public Transform T; public string Model; public Vector3 From; public AnimalView To; public float Age, Life = -1, Arc; }

        static Sprite disc, ring;
        public static Sprite DiscSprite => disc ? disc : disc = MakeSprite(r => Mathf.Clamp01((1 - r) * 12));
        public static Sprite RingSprite => ring ? ring : ring = MakeSprite(r => r > 1 ? 0 : Mathf.Max(.18f * r, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.8f, .94f, r))) * Mathf.Clamp01((1 - r) * 25));

        AssetCatalog catalog; ParticleSystem burst;
        readonly List<Ring> rings = new List<Ring>();
        readonly List<Ball> balls = new List<Ball>();

        static Sprite MakeSprite(System.Func<float, float> alpha)
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[n * n];
            for (int i = 0; i < px.Length; i++)
            {
                float x = (i % n + .5f) / n * 2 - 1, y = (i / n + .5f) / n * 2 - 1;
                px[i] = new Color(1, 1, 1, alpha(Mathf.Sqrt(x * x + y * y)));
            }
            t.SetPixels(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, n);
        }

        public void Init(AssetCatalog c)
        {
            catalog = c;
            burst = new GameObject("Burst").AddComponent<ParticleSystem>(); burst.transform.SetParent(transform, false);
            burst.Stop();
            var main = burst.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 1.1f; main.maxParticles = 600; main.loop = false; main.playOnAwake = false;
            var em = burst.emission; em.enabled = false;
            var sz = burst.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var pr = burst.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = new Material(catalog.SpriteMaterial) { mainTexture = DiscSprite.texture };
        }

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
            {
                r = new Ring { R = new GameObject("Ring").AddComponent<SpriteRenderer>() };
                r.R.transform.SetParent(transform, false); r.R.transform.rotation = Quaternion.Euler(90, 0, 0);
                r.R.sprite = RingSprite; r.R.sharedMaterial = catalog.SpriteMaterial; rings.Add(r);
            }
            r.T = 0; r.Life = life; r.Size = radius * 2; r.C = color; r.R.gameObject.SetActive(true);
            at.y = .16f; r.R.transform.position = at; r.R.transform.localScale = Vector3.zero;
        }

        public void Shoot(Vector3 from, AnimalView to, float life, string model)
        {
            var b = balls.Find(x => x.Life < 0 && x.Model == model);
            if (b == null) { b = new Ball { Model = model, T = Instantiate(catalog.Model(model), transform).transform }; b.T.localScale = Vector3.one * 2.6f; balls.Add(b); }
            b.From = from; b.To = to; b.Age = 0; b.Life = Mathf.Max(.05f, life); b.Arc = .25f + life; b.T.position = from; b.T.gameObject.SetActive(true);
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
