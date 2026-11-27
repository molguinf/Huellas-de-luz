using UnityEditor;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>Ajustes de importación de los modelos de El Rescoldo (Tools/Blender/Rescoldo). No afecta a otras carpetas.</summary>
    public class RescoldoAssetImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("04_Models/Rescoldo"))
                return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;                      // colisiones de malla
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            // Rediseño 2026-11-25: la capa artística calcula sus normales en Unity (facetadas). Las normales que llegan
            // del FBX en las mallas en rejilla se leían torcidas y pintaban bandas horizontales en la pared.
            if (assetPath.Contains("04_Models/Rescoldo/Arte/"))
            {
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalSmoothingAngle = 1f;
                importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
            }
            importer.importTangents = ModelImporterTangents.None;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.indexFormat = ModelImporterIndexFormat.UInt32;   // el suelo pasa de 65 000 vértices
            importer.useFileScale = true;
            importer.globalScale = 1f;
            importer.addCollider = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.weldVertices = false;
        }
    }
}
