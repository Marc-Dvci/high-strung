using System;
using System.Collections.Generic;
using ByteDance.PICO.IconConfigurator.Editor;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace HighStrung.Editor
{
    /// <summary>
    /// Makes the launcher icons from the two layers in Assets/HighStrung/Icon: the layered icon that has depth in the PICO launcher,
    /// through PICO's own Icon Configurator, and the usual Android ones.
    /// </summary>
    public static class Icon
    {
        const string Folder = "Assets/HighStrung/Icon/";

        [MenuItem("High Strung/Make Icons")]
        public static void Make()
        {
            var store = new IconConfiguratorStateStore();
            var import = new IconConfiguratorImportService();
            var config = store.LoadOrCreateConfigAsset();
            config.LastMode = IconConfiguratorMode.Manual;
            config.Manual.SetLayerAt(0, import.ImportLayer(Folder + "back.png", IconLayerKind.Background));
            config.Manual.SetLayerAt(1, import.ImportLayer(Folder + "fore.png", IconLayerKind.Foreground1));
            IconConfiguratorConfigNormalizer.Normalize(config);
            foreach (var l in config.Localizations) l.AppName = "High Strung";
            EditorUtility.SetDirty(config);
            var service = new IconApplyService(new IconConfiguratorValidator(), new IconCompositePreviewService(), new List<IIconExportAdapter>
            {
                new LayeredIconExportAdapter(), new AndroidAppNameExportAdapter(), new AndroidManifestExportAdapter(),
            });
            var result = service.Apply(config, store.GetConfigGuid());
            Debug.Log($"[HighStrung] layered icon: {result.WrittenFileCount} files: {string.Join(", ", result.WrittenPaths)}");
            SetAndroidIcons();
            AssetDatabase.SaveAssets();
        }

        /// <summary>The adaptive and the flat icon, for every place that has no depth.</summary>
        public static void SetAndroidIcons()
        {
            Texture2D back = Load("back.png"), fore = Load("fore.png"), flat = Load("flat.png");
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (var icon in icons)
                    if (kind == AndroidPlatformIconKind.Adaptive) icon.SetTextures(back, fore);
                    else icon.SetTexture(flat);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
        }

        static Texture2D Load(string file)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + file);
            if (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.mipmapEnabled)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + file) ?? throw new InvalidOperationException(file);
        }
    }
}
