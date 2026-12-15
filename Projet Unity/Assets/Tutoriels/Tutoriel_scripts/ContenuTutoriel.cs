using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Contenu d'un pop-up de tutoriel. Se modifie dans l'Inspector (aperçu en bas de l'Inspector).
/// Un tutoriel peut avoir plusieurs pages ; chaque page a un texte et, si on veut, une image,
/// un GIF ou une vidéo. Sans page, c'est le « texte » simple qui est affiché (ancien format).
/// </summary>
[CreateAssetMenu(fileName = "NouveauTutoriel", menuName = "Tutoriels/Contenu")]
public class ContenuTutoriel : ScriptableObject
{
    public string id;
    public string titre;
    [Tooltip("Une fois vu, le tutoriel peut être revu depuis « Tutoriels » dans le menu pause.")]
    public bool dansListeTutoriels = true;

    [TextArea(3, 8)]
    public string texte;

    public List<PageTutoriel> pages = new List<PageTutoriel>();

    [Header("Fenêtre")]
    [Tooltip("Vrai : taille d'origine du panneau, agrandie automatiquement quand une page contient un média.")]
    public bool tailleAutomatique = true;
    [Range(20f, 100f), Tooltip("Largeur de la fenêtre, en % de la largeur de l'écran.")]
    public float largeurPourcent = 70f;
    [Range(20f, 100f), Tooltip("Hauteur de la fenêtre, en % de la hauteur de l'écran.")]
    public float hauteurPourcent = 75f;

    [Header("Texte")]
    [Range(8f, 48f)] public float tailleTitre = 16f;
    [Range(8f, 48f), Tooltip("Taille maximale : le texte rétrécit tout seul s'il ne rentre pas.")]
    public float tailleTexte = 18f;
    public AlignementHorizontal alignementHorizontal = AlignementHorizontal.Centre;
    public AlignementVertical alignementVertical = AlignementVertical.Milieu;
    [Tooltip("Texte du bouton de la dernière page. Vide = « Continuer ».")]
    public string texteBoutonFermer = "";

    [Header("Boutons (bas de la fenêtre)")]
    [Range(60f, 300f)] public float largeurBoutons = 150f;
    [Range(24f, 100f), Tooltip("Hauteur des boutons : la zone de texte remonte pour leur laisser la place.")]
    public float hauteurBoutons = 42f;
    [Range(8f, 40f)] public float tailleTexteBoutons = 16f;

    /// <summary>Taille du texte d'une page : la sienne si elle est personnalisée, sinon celle du tutoriel.</summary>
    public float TailleTextePage(PageTutoriel page)
    {
        return page != null && page.tailleTextePerso ? page.tailleTexte : tailleTexte;
    }

    /// <summary>Pages à afficher : celles de la liste, ou une page avec le texte simple.</summary>
    public List<PageTutoriel> PagesAffichees()
    {
        if (pages != null && pages.Count > 0) return pages;
        return new List<PageTutoriel> { new PageTutoriel { texte = texte } };
    }

    public bool AUnMedia()
    {
        if (pages == null) return false;
        foreach (PageTutoriel p in pages)
            if (p != null && p.AUnMedia) return true;
        return false;
    }

    public bool EstVide()
    {
        foreach (PageTutoriel p in PagesAffichees())
            if (p != null && (!string.IsNullOrWhiteSpace(p.texte) || p.AUnMedia)) return false;
        return true;
    }
}

public enum TypeMedia { Aucun, Image, [InspectorName("GIF")] Gif, [InspectorName("Vidéo")] Video }

// Les numéros sont enregistrés dans les fichiers : ne pas les changer.
public enum DispositionMedia
{
    [InspectorName("Au-dessus du texte")] Haut = 0,
    [InspectorName("En dessous du texte")] Bas = 3,
    [InspectorName("À gauche du texte")] Gauche = 1,
    [InspectorName("À droite du texte")] Droite = 2
}

public enum AlignementHorizontal { Gauche, Centre, Droite, [InspectorName("Justifié")] Justifie }

public enum AlignementVertical { Haut, Milieu, Bas }

[Serializable]
public class PageTutoriel
{
    [TextArea(3, 8)]
    public string texte;

    [Tooltip("Faux : la page utilise la taille du texte du tutoriel.")]
    public bool tailleTextePerso = false;
    [Range(8f, 48f), Tooltip("Taille maximale : le texte rétrécit tout seul s'il ne rentre pas.")]
    public float tailleTexte = 18f;

    public TypeMedia typeMedia = TypeMedia.Aucun;

    // Image fixe
    public Sprite image;

    // GIF : suite d'images jouées en boucle (remplie automatiquement depuis un fichier .gif)
    public List<Sprite> imagesGif = new List<Sprite>();
    [Min(0.1f)] public float imagesParSeconde = 10f;

    // Vidéo (.mp4, .webm…)
    public VideoClip video;
    public bool videoEnBoucle = true;
    public bool videoAvecSon = false;

    public DispositionMedia disposition = DispositionMedia.Haut;
    [Range(0.2f, 0.8f), Tooltip("Part de la zone occupée par le média (le reste est pour le texte).")]
    public float tailleMedia = 0.55f;

#if UNITY_EDITOR
    // Fichier .gif d'origine : sert seulement dans l'éditeur pour extraire les images.
    public Texture2D gifSource;
#endif

    public bool AUnMedia
    {
        get
        {
            switch (typeMedia)
            {
                case TypeMedia.Image: return image != null;
                case TypeMedia.Gif: return imagesGif != null && imagesGif.Count > 0;
                case TypeMedia.Video: return video != null;
                default: return false;
            }
        }
    }
}
