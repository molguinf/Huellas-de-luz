using UnityEditor;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>Ajustes de importación de los modelos y el audio generados por los scripts de Tools/.</summary>
    public class Mundo1AssetImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("04_Models/Mundo1"))
                return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true; // ScatterField combina estas mallas
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.useFileScale = true;
            importer.globalScale = 1f;
            importer.addCollider = false;
            importer.animationType = ModelImporterAnimationType.None;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("05_Audio/Mundo1") && !assetPath.Contains("Huellas/Sonidos"))
                return;
            var importer = (AudioImporter)assetImporter;
            bool longClip = assetPath.Contains("/Mus_") || assetPath.Contains("/Amb_");
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = longClip ? UnityEngine.AudioClipLoadType.Streaming : UnityEngine.AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = UnityEngine.AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
        }
    }
}
