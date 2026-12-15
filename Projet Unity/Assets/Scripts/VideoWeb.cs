using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// En WebGL, un VideoPlayer ne sait pas lire un VideoClip : il faut une URL.
/// Les vidéos sont donc copiées dans StreamingAssets/Videos au moment du build (voir VideosWebBuild)
/// et lues par URL. Dans l'éditeur et sur PC, on garde le VideoClip normal.
/// </summary>
public static class VideoWeb
{
    public const string Dossier = "Videos";

    /// <summary>Nom de fichier utilisé dans StreamingAssets pour un clip.</summary>
    public static string NomFichier(string nomClip)
    {
        char[] c = nomClip.ToCharArray();
        for (int i = 0; i < c.Length; i++)
            if (!char.IsLetterOrDigit(c[i]) && c[i] != '-') c[i] = '_';
        return new string(c) + ".mp4";
    }

    /// <summary>Configure le lecteur pour lire ce clip, quelle que soit la plateforme.</summary>
    public static void Assigner(VideoPlayer lecteur, VideoClip clip)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        lecteur.source = VideoSource.Url;
        lecteur.url = Application.streamingAssetsPath + "/" + Dossier + "/" + NomFichier(clip.name);
#else
        lecteur.source = VideoSource.VideoClip;
        lecteur.clip = clip;
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    // Les VideoPlayer déjà placés dans les scènes (ex. fond du menu principal) utilisent un VideoClip :
    // on les bascule en lecture par URL à chaque chargement de scène.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) => Convertir();
        Convertir();
    }

    static void Convertir()
    {
        foreach (VideoPlayer lecteur in Object.FindObjectsByType<VideoPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (lecteur.source != VideoSource.VideoClip || lecteur.clip == null) continue;
            bool jouer = lecteur.playOnAwake;
            VideoClip clip = lecteur.clip;
            lecteur.Stop();
            Assigner(lecteur, clip);
            if (jouer && lecteur.gameObject.activeInHierarchy) lecteur.Play();
        }
    }
#endif

    /// <summary>Dimensions de la vidéo (inconnues en WebGL : on prend du 16/9).</summary>
    public static Vector2Int Taille(VideoClip clip)
    {
        int l = (int)clip.width, h = (int)clip.height;
        if (l <= 0 || h <= 0) { l = 1280; h = 720; }
        return new Vector2Int(Mathf.Clamp(l, 16, 1920), Mathf.Clamp(h, 16, 1080));
    }
}
