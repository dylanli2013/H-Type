using UnityEngine;
using UnityEngine.UI;

namespace ASLSpaceDefense
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Starfield : MaskableGraphic
    {
        private const int StarCount = 88;
        private readonly Vector3[] stars = new Vector3[StarCount];
        private float travel;
        public bool Moving { private get; set; } = true;

        protected override void Awake()
        {
            base.Awake();
            var random = new System.Random(3524);
            for (int i = 0; i < stars.Length; i++)
                stars[i] = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
        }

        private void Update()
        {
            if (!Moving) return;
            travel = Mathf.Repeat(travel + Time.deltaTime * 0.016f, 2f);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            for (int i = 0; i < stars.Length; i++)
            {
                var star = stars[i];
                float x = rect.xMin + star.x * rect.width;
                float y = rect.yMin + Mathf.Repeat(star.y - travel * (i % 2 == 0 ? 1f : 0.5f), 1f) * rect.height;
                float size = Mathf.Lerp(1.0f, 2.7f, star.z * star.z);
                Color color = Palette.Cyan;
                color.a = 0.14f + star.z * 0.53f;
                int vertex = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x, y), color, Vector2.zero);
                mesh.AddVert(new Vector3(x, y + size), color, Vector2.up);
                mesh.AddVert(new Vector3(x + size, y + size), color, Vector2.one);
                mesh.AddVert(new Vector3(x + size, y), color, Vector2.right);
                mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
                mesh.AddTriangle(vertex, vertex + 2, vertex + 3);
            }
        }
    }
}
