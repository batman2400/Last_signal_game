using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Unpacks an FBX from a committed source archive the first time a scene builder
/// needs it. This keeps the large demo downloads in one place instead of
/// duplicating them as extracted assets in version control.
/// </summary>
public static class ArchiveModelUtility
{
    public static GameObject EnsureFbx(string archivePath, string fbxEntrySuffix, string outputFbxPath)
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(outputFbxPath);
        if (existing != null)
            return existing;

        if (!File.Exists(archivePath))
        {
            Debug.LogWarning("[ArchiveModel] Missing archive " + archivePath);
            return null;
        }

        try
        {
            using (ZipArchive archive = ZipFile.OpenRead(archivePath))
            {
                ZipArchiveEntry entry = archive.Entries.FirstOrDefault(e =>
                    e.FullName.EndsWith(fbxEntrySuffix, StringComparison.OrdinalIgnoreCase));
                if (entry == null)
                {
                    Debug.LogError("[ArchiveModel] " + fbxEntrySuffix + " not found in " + archivePath);
                    return null;
                }

                string directory = Path.GetDirectoryName(outputFbxPath);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                entry.ExtractToFile(outputFbxPath, true);
            }

            AssetDatabase.ImportAsset(outputFbxPath, ImportAssetOptions.ForceSynchronousImport);
            GameObject imported = AssetDatabase.LoadAssetAtPath<GameObject>(outputFbxPath);
            if (imported == null)
                Debug.LogError("[ArchiveModel] Unity did not import " + outputFbxPath);
            return imported;
        }
        catch (Exception exception)
        {
            Debug.LogError("[ArchiveModel] Failed to unpack " + archivePath + ": " + exception.Message);
            return null;
        }
    }

    public static Bounds RendererBounds(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        Bounds bounds = default;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.enabled)
                continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return bounds;
    }

    public static void StripColliders(GameObject root)
    {
        Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
                UnityEngine.Object.DestroyImmediate(colliders[i]);
        }
    }

    public static void SetMaterial(GameObject root, Material material)
    {
        if (root == null || material == null)
            return;

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].sharedMaterial = material;
        }
    }

    /// <summary>
    /// Scales the model so its longest horizontal side matches targetLength,
    /// turns it to face the supplied yaw and puts its feet on groundPoint - groundDrop.
    /// </summary>
    public static void FitModel(Transform model, Vector3 groundPoint, float targetLength, float yawDegrees, float groundDrop)
    {
        if (model == null)
            return;

        model.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
        Bounds bounds = RendererBounds(model);
        float longest = Mathf.Max(bounds.size.x, bounds.size.z);
        float scale = targetLength / Mathf.Max(0.0001f, longest);
        model.localScale = Vector3.one * scale;

        bounds = RendererBounds(model);
        Vector3 feet = new Vector3(groundPoint.x, groundPoint.y - groundDrop, groundPoint.z);
        model.position += new Vector3(feet.x - bounds.center.x, feet.y - bounds.min.y, feet.z - bounds.center.z);
    }
}
