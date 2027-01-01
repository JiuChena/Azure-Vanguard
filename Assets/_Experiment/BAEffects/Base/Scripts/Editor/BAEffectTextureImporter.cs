using System;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace AzureVanguard.Experiments.BAEffects
{
    [ScriptedImporter(1, "batex")]
    public sealed class BAEffectTextureImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext context)
        {
            using var reader = File.OpenText(context.assetPath);
            string textureName = reader.ReadLine();
            string[] settings = reader.ReadLine().Split(' ');
            bool linear = settings[0] == "linear";
            bool mipmaps = settings[1] == "mipmaps";
            byte[] png = Convert.FromBase64String(reader.ReadToEnd());

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipmaps, linear)
            {
                name = textureName,
                filterMode = (FilterMode)int.Parse(settings[2]),
                anisoLevel = int.Parse(settings[3]),
                wrapModeU = (TextureWrapMode)int.Parse(settings[4]),
                wrapModeV = (TextureWrapMode)int.Parse(settings[5]),
                wrapModeW = (TextureWrapMode)int.Parse(settings[6]),
                mipMapBias = float.Parse(settings[7], System.Globalization.CultureInfo.InvariantCulture)
            };

            if (!texture.LoadImage(png, markNonReadable: true))
            {
                DestroyImmediate(texture);
                context.LogImportError("Could not decode the source texture.");
                return;
            }

            context.AddObjectToAsset("Texture", texture);
            context.SetMainObject(texture);
        }
    }
}
