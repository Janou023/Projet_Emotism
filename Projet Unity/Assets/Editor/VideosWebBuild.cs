using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Avant un build WebGL, copie toutes les vidéos du projet dans Assets/StreamingAssets/Videos
/// (lues ensuite par URL, voir VideoWeb). Les copies sont supprimées après le build.
/// </summary>
public class VideosWebBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder => 0;

    static string DossierCible => Path.Combine(Application.dataPath, "StreamingAssets", VideoWeb.Dossier);

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.WebGL) return;

        Directory.CreateDirectory(DossierCible);
        foreach (string guid in AssetDatabase.FindAssets("t:VideoClip"))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            if (!chemin.StartsWith("Assets/")) continue;
            string nom = VideoWeb.NomFichier(Path.GetFileNameWithoutExtension(chemin));
            File.Copy(chemin, Path.Combine(DossierCible, nom), true);
        }
        AssetDatabase.Refresh();
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.WebGL) return;
        if (Directory.Exists(DossierCible)) Directory.Delete(DossierCible, true);
        string meta = DossierCible + ".meta";
        if (File.Exists(meta)) File.Delete(meta);
        AssetDatabase.Refresh();
    }
}
