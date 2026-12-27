using System.IO;
using UnityEngine;

namespace SilksongStitchedMaps
{
    // Keep the native renderer, tint, label and selection logic. Only the white ink mask changes.
    internal static class SeaSprite
    {
        private static Sprite? cached;

        internal static Sprite? Get()
        {
            if (cached) return cached;
            using var stream = typeof(SeaSprite).Assembly.GetManifestResourceStream("SilksongStitchedMaps.LowerSea.png");
            if (stream == null) return null;
            using var reader = new BinaryReader(stream);
            var bytes = reader.ReadBytes((int)stream.Length);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            if (!ImageConversion.LoadImage(texture, bytes, true))
            {
                Object.Destroy(texture);
                return null;
            }

            // The label anchor in the source PNG is (332, 252) measured from the top left.
            var rect = new Rect(0, 0, texture.width, texture.height);
            var pivot = new Vector2(332f / rect.width, 1f - 252f / rect.height);
            cached = Sprite.Create(texture, rect, pivot, 100f, 0, SpriteMeshType.FullRect);
            return cached;
        }

        internal static void Release()
        {
            if (!cached) return;
            Object.Destroy(cached!.texture);
            Object.Destroy(cached);
            cached = null;
        }
    }
}
