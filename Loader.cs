using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine.Experimental.Rendering;
using UnityEngine;

namespace MortalGlory2_RangeFinder
{
    internal static class Loader
    {
        public static Sprite LoadSprite(string name, IResourceSource source, Rect? rect = null, int ppu = 1, Vector2? pivot = null)
        {
            return LoadSprite(name: name, source: source, ppu: ppu, anisoLevel: 1, filterMode: FilterMode.Bilinear, generateMipMaps: true, rect: rect, pivot: pivot);
        }


        public static Sprite LoadSprite(string name, IResourceSource source, int ppu, int anisoLevel, FilterMode filterMode, bool generateMipMaps = false, Rect? rect = null, Vector2? pivot = null)
        {
            using Stream resource = source.Load(name);

            if (resource == null)
                return null;

            using var memoryStream = new MemoryStream();
            var buffer = new byte[16384];

            int count;
            while ((count = resource!.Read(buffer, 0, buffer.Length)) > 0)
                memoryStream.Write(buffer, 0, count);

            //var spriteTexture = new Texture2D(1, 1, TextureFormat.ARGB32, true)
            var texGenFlags = TextureCreationFlags.None;
            if (generateMipMaps)
                texGenFlags |= TextureCreationFlags.MipChain;
            var spriteTexture = new Texture2D(1, 1, GraphicsFormat.R8G8B8A8_SRGB, texGenFlags)
            {
                anisoLevel = anisoLevel,
                filterMode = filterMode
            };


            // can't be used on background threads
            spriteTexture.LoadImage(memoryStream.ToArray());

            if (rect == null)
                rect = new Rect(0, 0, spriteTexture.width, spriteTexture.height);

            if (pivot == null) { pivot = new Vector2(0.5f, 0.5f); }
            var sprite = Sprite.Create(spriteTexture, rect.Value, (Vector2)pivot, ppu);

            //spriteTexture.Apply(true, true);
            return sprite;

        }
    }
}
