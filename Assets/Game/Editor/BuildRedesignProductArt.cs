using System;
using System.Linq;
using RocketRaja.Core;
using UnityEditor;
using UnityEngine;

namespace RocketRaja.Editor
{
    public static partial class BuildRedesignUI
    {
        public const string ProductArtPath = "Assets/Game/RedesignUI/Product Appearances.asset";
        public const string ProductLevelArtFolder = "Assets/Game/ClassicUI/Art/Product Levels";
        const int ProductCellSize = 224, ProductColumns = 5, ProductRows = 2;

        public static void AddProductAppearances()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Require compiled Edit Mode");
            LoadAssets();
            var art = ImportProductAppearanceAsset();
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var router = root.GetComponent<RedesignScreenRouter>();
                router.home.productArt = art;
                router.productDetails.productArt = art;
                ApplyTalentArt(root);
                if (!router.productDetails.appearance)
                {
                    var description = FlowText(router.productDetails.productImage.transform.parent,
                        "product-appearance", "Current display: Basic", 13);
                    description.transform.SetSiblingIndex(router.productDetails.productImage.transform.GetSiblingIndex() + 1);
                    router.productDetails.appearance = description;
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Debug.Log("REDESIGN_PRODUCT_APPEARANCES_SAVED " + art.appearances.Length);
        }

        internal static RedesignProductArt ImportProductAppearanceAsset()
        {
            var sprites = Catalog.ProductIds.SelectMany(ImportProductFamily).ToArray();
            if (sprites.Length != 8 * RedesignEngine.ProductAppearanceCount || sprites.Any(sprite => !sprite))
                throw new InvalidOperationException("All product levels require an imported sprite.");

            var art = AssetDatabase.LoadAssetAtPath<RedesignProductArt>(ProductArtPath);
            if (!art)
            {
                art = ScriptableObject.CreateInstance<RedesignProductArt>();
                AssetDatabase.CreateAsset(art, ProductArtPath);
            }
            art.appearances = sprites;
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssetIfDirty(art);
            return art;
        }

        static Sprite[] ImportProductFamily(string product)
        {
            string path = $"{ProductLevelArtFolder}/{product}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidOperationException("Missing product artwork: " + path);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != ProductColumns * ProductCellSize || height != ProductRows * ProductCellSize)
                throw new InvalidOperationException("Unexpected product atlas dimensions: " + path);

            var slices = Enumerable.Range(0, RedesignEngine.ProductAppearanceCount).Select(tier =>
                new SpriteMetaData
                {
                    name = $"{product}-level-{RedesignEngine.ProductAppearanceLevel(tier)}",
                    rect = new Rect(tier % ProductColumns * ProductCellSize,
                        (ProductRows - 1 - tier / ProductColumns) * ProductCellSize, ProductCellSize, ProductCellSize),
                    alignment = (int)SpriteAlignment.Center
                }).ToArray();

#pragma warning disable 0618
            if (importer.spriteImportMode != SpriteImportMode.Multiple ||
                !importer.spritesheet.Select(s => (s.name, s.rect)).SequenceEqual(slices.Select(s => (s.name, s.rect))))
            {
                importer.textureType = TextureImporterType.Sprite;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritesheet = slices;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
#pragma warning restore 0618

            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            return slices.Select(slice => sprites[slice.name]).ToArray();
        }
    }
}
