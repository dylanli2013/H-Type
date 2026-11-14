using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace ASLSpaceDefense
{
    internal sealed class BattleView
    {
        private sealed class Shot
        {
            public Image Image;
            public EnemyView Victim;
            public Vector2 From;
            public Vector2 To;
            public float Time;
        }

        private sealed class Spark
        {
            public Image Image;
            public Vector2 Origin;
            public Vector2 Velocity;
            public float Time;
            public float Duration;
            public Color Color;
        }

        private static readonly Vector2 PlayerPosition = new(0.5f, 0.09f);
        private readonly RectTransform field;
        private readonly RectTransform world;
        private readonly RectTransform player;
        private readonly EnemyView prefab;
        private readonly Sprite glow;
        private readonly Dictionary<Enemy, EnemyView> views = new();
        private readonly List<Shot> shots = new();
        private readonly List<Spark> sparks = new();
        private readonly ObjectPool<Image> beamPool;
        private readonly ObjectPool<Image> sparkPool;
        private float shake;
        private float lossTime;

        public BattleView(RectTransform field, Sprite ship, Sprite glow, EnemyView prefab)
        {
            this.field = field;
            this.prefab = prefab;
            this.glow = glow;
            world = DefenseUI.Fill(field, "Ships and effects");
            var line = DefenseUI.Rect(field, "Defense line", new Vector2(0.035f, 0.18f), new Vector2(0.965f, 0.18f),
                Vector2.zero, new Vector2(0f, 1.5f));
            DefenseUI.Image(line, Palette.Line);
            line.SetAsFirstSibling();
            player = DefenseUI.Rect(world, "Player ship", PlayerPosition, PlayerPosition);
            player.sizeDelta = new Vector2(80, 80);
            DefenseUI.Image(DefenseUI.Box(player, "Engine glow", 0, -15, 67, 67),
                new Color(Palette.Cyan.r, Palette.Cyan.g, Palette.Cyan.b, 0.36f), glow);
            DefenseUI.Image(DefenseUI.Fill(player, "Hull"), Color.white, ship);
            beamPool = new ObjectPool<Image>(() => NewEffect("Laser", glow), Activate, Deactivate);
            sparkPool = new ObjectPool<Image>(() => NewEffect("Spark", glow), Activate, Deactivate);
        }

        public void Spawn(Enemy enemy)
        {
            var view = Object.Instantiate(prefab, world);
            view.name = enemy.Word;
            view.Draw(enemy, false);
            Position(view.Rect, Point(enemy));
            views.Add(enemy, view);
        }

        public void Fire(Enemy enemy)
        {
            if (!views.Remove(enemy, out var victim)) return;
            victim.Draw(enemy, true);
            Vector2 target = Point(enemy);
            Aim(target);
            var beam = beamPool.Get();
            beam.color = Palette.Cyan;
            beam.rectTransform.sizeDelta = new Vector2(13, 58);
            var angle = PixelDirection(PlayerPosition, target);
            beam.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            Position(beam.rectTransform, PlayerPosition);
            shots.Add(new Shot { Image = beam, Victim = victim, From = PlayerPosition, To = target });
            Burst(PlayerPosition, Palette.Cyan, 4);
        }

        public void Lose()
        {
            lossTime = 0.46f;
            shake = 0.23f;
            Burst(PlayerPosition, Palette.Orange, 18);
        }

        public void Tick(DefenseRun run, float deltaTime)
        {
            foreach (var pair in views)
            {
                Position(pair.Value.Rect, Point(pair.Key));
                pair.Value.Draw(pair.Key, pair.Key == run.Target);
            }
            if (run.Target != null) Aim(Point(run.Target));

            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var shot = shots[i];
                shot.Time += deltaTime;
                Position(shot.Image.rectTransform, Vector2.Lerp(shot.From, shot.To, shot.Time / 0.23f));
                if (shot.Time < 0.23f) continue;
                beamPool.Release(shot.Image);
                Object.Destroy(shot.Victim.gameObject);
                Burst(shot.To, Palette.Orange, 12);
                shake = Mathf.Max(shake, 0.14f);
                shots.RemoveAt(i);
            }

            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var spark = sparks[i];
                spark.Time += deltaTime;
                float fraction = spark.Time / spark.Duration;
                if (fraction >= 1)
                {
                    sparkPool.Release(spark.Image);
                    sparks.RemoveAt(i);
                    continue;
                }
                spark.Image.rectTransform.anchoredPosition = spark.Origin + spark.Velocity * spark.Time;
                var color = spark.Color;
                color.a *= 1f - fraction;
                spark.Image.color = color;
            }

            if (lossTime > 0)
            {
                lossTime -= deltaTime;
                player.localScale = Vector3.one * Mathf.Clamp01(lossTime / 0.46f);
                player.Rotate(0, 0, 550f * deltaTime);
            }

            shake = Mathf.Max(0, shake - deltaTime);
            world.anchoredPosition = shake > 0 ? Random.insideUnitCircle * (shake * 25f) : Vector2.zero;
        }

        private void Burst(Vector2 at, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var image = sparkPool.Get();
                Position(image.rectTransform, at);
                image.rectTransform.sizeDelta = Vector2.one * Random.Range(6f, 20f);
                image.color = color;
                sparks.Add(new Spark
                {
                    Image = image, Origin = Vector2.zero, Color = color,
                    Velocity = Random.insideUnitCircle * Random.Range(55f, 205f),
                    Duration = Random.Range(0.22f, 0.48f)
                });
            }
        }

        private static Vector2 Point(Enemy enemy) =>
            new(enemy.Lane, Mathf.Lerp(0.18f, 0.90f, enemy.Distance / DefenseRun.ApproachDistance));

        private static void Position(RectTransform rect, Vector2 point)
        {
            rect.anchorMin = rect.anchorMax = point;
            rect.anchoredPosition = Vector2.zero;
        }

        private void Aim(Vector2 target) => player.localRotation = Quaternion.Euler(0, 0, PixelDirection(PlayerPosition, target));

        private float PixelDirection(Vector2 from, Vector2 to)
        {
            var direction = Vector2.Scale(to - from, field.rect.size);
            return Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg;
        }

        private Image NewEffect(string name, Sprite sprite) =>
            DefenseUI.Image(DefenseUI.Box(world, name, 0, 0, 12, 12), Color.white, sprite);

        private static void Activate(Image image)
        {
            image.transform.SetAsLastSibling();
            image.gameObject.SetActive(true);
        }

        private static void Deactivate(Image image) => image.gameObject.SetActive(false);
    }
}
