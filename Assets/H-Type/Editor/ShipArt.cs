using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ASLSpaceDefense.Editor
{
    internal static class ShipArt
    {
        private const int Size = 128;

        public static Sprite MakeShip(string path, bool enemy)
        {
            var hull = enemy ? new Color32(255, 153, 90, 255) : new Color32(131, 223, 244, 255);
            var shadow = enemy ? new Color32(158, 67, 62, 255) : new Color32(43, 101, 147, 255);
            var light = enemy ? new Color32(255, 227, 166, 255) : new Color32(235, 252, 255, 255);
            var glass = enemy ? new Color32(255, 104, 99, 255) : new Color32(61, 254, 234, 255);
            return Write(path, (x, y) =>
            {
                if (enemy) y = 128 - y;
                float side = Mathf.Abs(x - 64);
                if (Inside(side, y, 0, 114, 22, 62, 48, 48, 52, 19, 19, 32, 0, 25))
                {
                    if (Inside(side, y, 4, 48, 38, 41, 46, 22, 18, 32)) return shadow;
                    if (Inside(side, y, 0, 105, 12, 72, 7, 51, 0, 47)) return light;
                    if (Inside(side, y, 0, 83, 7, 67, 4, 59, 0, 57)) return glass;
                    return hull;
                }
                if (Inside(side, y, 3, 30, 14, 35, 12, 18, 5, 14)) return glass;
                return Color.clear;
            });
        }

        public static Sprite MakeGlow(string path) => Write(path, (x, y) =>
        {
            float distance = Vector2.Distance(new Vector2(x, y), new Vector2(64, 64)) / 63f;
            return new Color(1, 1, 1, Mathf.Pow(Mathf.Max(0, 1 - distance), 2f));
        });

        public static Sprite MakeRing(string path) => Write(path, (x, y) =>
        {
            float a = Mathf.Abs(x - 64);
            float b = Mathf.Abs(y - 64);
            bool bracket = (a >= 54 && a < 58 && b >= 33 && b < 58) ||
                           (b >= 54 && b < 58 && a >= 33 && a < 58);
            return bracket ? Color.white : Color.clear;
        });

        private static bool Inside(float x, float y, params float[] vertices)
        {
            bool inside = false;
            int previous = vertices.Length - 2;
            for (int i = 0; i < vertices.Length; i += 2)
            {
                float a = vertices[i + 1];
                float b = vertices[previous + 1];
                if ((a > y) != (b > y) &&
                    x < (vertices[previous] - vertices[i]) * (y - a) / (b - a) + vertices[i])
                    inside = !inside;
                previous = i;
            }
            return inside;
        }

        private static Sprite Write(string path, Func<float, float, Color> pixel)
        {
            var image = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            try
            {
                var pixels = new Color32[Size * Size];
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    Color sum = Color.clear;
                    for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                    {
                        Color sample = pixel(x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f);
                        sum += new Color(sample.r * sample.a, sample.g * sample.a, sample.b * sample.a, sample.a);
                    }
                    pixels[y * Size + x] = sum.a > 0
                        ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / 4f)
                        : Color.clear;
                }
                image.SetPixels32(pixels);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(image);
            }
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
