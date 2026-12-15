using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Pop-up de tutoriel : titre, pages (texte + image / GIF / vidéo), boutons Précédent / Suivant.
/// Les éléments des médias et le bouton Précédent sont créés par code dans le panneau existant.
/// La taille, les polices et la mise en page se règlent dans chaque ContenuTutoriel.
/// </summary>
public class TutorielPopUP : MonoBehaviour
{
    [SerializeField] private TMP_Text titreText;
    [SerializeField] private TMP_Text contenuText;
    [SerializeField, Min(0f)] private float dureeFondu = 0.25f;

    [Header("Pages et médias")]
    [Tooltip("Taille automatique de la fenêtre quand une page contient un média, en % de l'écran.")]
    [SerializeField] private Vector2 pourcentAvecMedia = new Vector2(85f, 90f);
    [SerializeField] private string texteSuivant = "Suivant";
    [SerializeField] private string textePrecedent = "Précédent";

    public TMP_Text TitreText => titreText;
    public TMP_Text ContenuText => contenuText;
    public Vector2 PourcentAvecMedia => pourcentAvecMedia;

    // Le canvas des tutoriels (voir GestionnaireTutoriels) : référence 600×400, mélange largeur/hauteur 0,5
    public static readonly Vector2 ResolutionReference = new Vector2(600f, 400f);

    // Positions fixes du panneau d'origine (titre en haut à gauche, bouton en bas à droite)
    public const float MargeHautTitre = 17f;
    public const float EspaceSousTitre = 7f;
    public const float MargeBouton = 14f;          // écart entre les boutons et les bords de la fenêtre
    public const float EspaceAuDessusBoutons = 6f;  // écart entre les boutons et la zone de texte
    public const float LargeurIndicateurPage = 80f;

    /// <summary>Hauteur réservée en bas de la fenêtre pour les boutons.</summary>
    public static float HauteurZoneBas(ContenuTutoriel contenu)
    {
        return MargeBouton + contenu.hauteurBoutons + EspaceAuDessusBoutons;
    }

    private Action onClosed;
    private CanvasGroup groupeCanvas;
    private Coroutine transition;

    // Mise en page d'origine
    private bool miseEnPageMemorisee;
    private RectTransform panneau;
    private Vector2 tailleSansMedia;
    private RectTransform zoneDescription;
    private Ancrage descriptionOrigine;
    private Vector2 texteOffsetMin, texteOffsetMax;
    private RectTransform fondTitre;

    // Navigation
    private Button boutonContinuer;
    private TMP_Text texteBoutonContinuer;
    private string texteContinuerOrigine;
    private Button boutonPrecedent;
    private TMP_Text indicateurPage;

    // Média
    private RectTransform zoneMedia;
    private Image imageMedia;
    private RawImage imageVideo;
    private AspectRatioFitter ratioVideo;
    private VideoPlayer lecteurVideo;
    private RenderTexture textureVideo;

    private List<PageTutoriel> pages = new List<PageTutoriel>();
    private ContenuTutoriel contenuActuel;
    private int pageCourante;
    private float tempsGif;

    public void Configurer(TMP_Text titre, TMP_Text contenu)
    {
        titreText = titre;
        contenuText = contenu;
    }

    public bool ShowPopUp(ContenuTutoriel contenu)
    {
        return ShowPopUp(contenu, null);
    }

    public bool ShowPopUp(ContenuTutoriel contenu, Action onClosed)
    {
        if (contenu == null)
        {
            Debug.LogWarning("Aucun contenu de tutoriel n'a ete fourni.", this);
            return false;
        }

        if (titreText == null || contenuText == null)
        {
            Debug.LogError("Assigne les champs TMP du panneau dans l'Inspector.", this);
            return false;
        }

        this.onClosed = onClosed;
        if (transition != null) StopCoroutine(transition);
        groupeCanvas = ObtenirGroupeCanvas();
        // Activé AVANT de remplir les pages : un VideoPlayer désactivé refuse de démarrer.
        gameObject.SetActive(true);
        groupeCanvas.alpha = 0f;
        groupeCanvas.interactable = false;
        groupeCanvas.blocksRaycasts = true;

        MemoriserMiseEnPage();
        contenuActuel = contenu;
        pages = contenu.PagesAffichees();
        AppliquerStyle(contenu);
        AppliquerBoutons(contenu);
        AppliquerTailleFenetre(contenu);
        AfficherPage(0);

        transition = StartCoroutine(AnimerFondu(1f, false));
        return true;
    }

    /// <summary>Bouton « Continuer » : page suivante, ou fermeture sur la dernière page.</summary>
    public void ClosePopUp()
    {
        if (pageCourante < pages.Count - 1)
        {
            AfficherPage(pageCourante + 1);
            return;
        }
        FermerPopUp();
    }

    public void PagePrecedente()
    {
        if (pageCourante > 0) AfficherPage(pageCourante - 1);
    }

    /// <summary>Ferme le pop-up quelle que soit la page affichée.</summary>
    public void FermerPopUp()
    {
        if (transition != null) StopCoroutine(transition);
        groupeCanvas = ObtenirGroupeCanvas();
        groupeCanvas.interactable = false;
        groupeCanvas.blocksRaycasts = true;
        transition = StartCoroutine(AnimerFondu(0f, true));
    }

    void Update()
    {
        if (pages == null || pageCourante >= pages.Count) return;
        PageTutoriel page = pages[pageCourante];
        if (page == null || page.typeMedia != TypeMedia.Gif || imageMedia == null) return;
        if (page.imagesGif == null || page.imagesGif.Count == 0) return;

        tempsGif += Time.unscaledDeltaTime;
        int index = (int)(tempsGif * Mathf.Max(0.1f, page.imagesParSeconde)) % page.imagesGif.Count;
        imageMedia.sprite = page.imagesGif[index];
    }

    void OnDestroy()
    {
        LibererVideo();
    }

    // ------------------------------------------------------------ pages

    void AfficherPage(int index)
    {
        pageCourante = Mathf.Clamp(index, 0, Mathf.Max(0, pages.Count - 1));
        PageTutoriel page = pages.Count > 0 ? pages[pageCourante] : null;
        string texte = page != null ? page.texte : "";
        bool aTexte = !string.IsNullOrWhiteSpace(texte);
        bool aMedia = page != null && page.AUnMedia;

        contenuText.text = texte ?? "";
        float tailleTexte = contenuActuel != null ? contenuActuel.TailleTextePage(page) : contenuText.fontSizeMax;
        contenuText.fontSizeMin = Mathf.Min(8f, tailleTexte);
        contenuText.fontSizeMax = tailleTexte;
        contenuText.fontSize = tailleTexte;
        contenuText.gameObject.SetActive(aTexte || !aMedia);
        DisposerTexteEtMedia(page, aTexte, aMedia);
        AfficherMedia(page, aMedia);
        MettreAJourNavigation();
    }

    void MettreAJourNavigation()
    {
        bool plusieurs = pages.Count > 1;
        bool derniere = pageCourante >= pages.Count - 1;

        if (texteBoutonContinuer != null)
        {
            string fin = contenuActuel != null && !string.IsNullOrWhiteSpace(contenuActuel.texteBoutonFermer)
                ? contenuActuel.texteBoutonFermer : texteContinuerOrigine;
            texteBoutonContinuer.text = derniere ? fin : texteSuivant;
        }

        if (plusieurs) CreerNavigation();
        if (boutonPrecedent != null) boutonPrecedent.gameObject.SetActive(plusieurs && pageCourante > 0);
        if (indicateurPage != null)
        {
            indicateurPage.gameObject.SetActive(plusieurs);
            indicateurPage.text = (pageCourante + 1) + " / " + pages.Count;
        }
    }

    // ------------------------------------------------------------ mise en page

    void MemoriserMiseEnPage()
    {
        if (miseEnPageMemorisee) return;
        miseEnPageMemorisee = true;

        panneau = (RectTransform)transform;
        tailleSansMedia = panneau.sizeDelta;

        RectTransform rectTexte = contenuText.rectTransform;
        texteOffsetMin = rectTexte.offsetMin;
        texteOffsetMax = rectTexte.offsetMax;

        zoneDescription = rectTexte.parent as RectTransform;
        if (zoneDescription != null) descriptionOrigine = Ancrage.De(zoneDescription);
        fondTitre = titreText.rectTransform.parent as RectTransform;

        Transform bouton = transform.Find("BoutonContinuer");
        boutonContinuer = bouton != null ? bouton.GetComponent<Button>() : GetComponentInChildren<Button>(true);
        if (boutonContinuer != null)
        {
            texteBoutonContinuer = boutonContinuer.GetComponentInChildren<TMP_Text>(true);
            if (texteBoutonContinuer != null) texteContinuerOrigine = texteBoutonContinuer.text;
        }
    }

    void AppliquerStyle(ContenuTutoriel contenu)
    {
        titreText.text = contenu.titre;
        titreText.enableAutoSizing = false;
        titreText.fontSize = contenu.tailleTitre;

        // Le cadre du titre s'adapte à la longueur et à la taille du titre
        if (fondTitre != null && fondTitre != panneau)
        {
            float largeur = titreText.GetPreferredValues(contenu.titre ?? "").x + 16f;
            fondTitre.sizeDelta = new Vector2(Mathf.Max(80f, largeur), HauteurTitre(contenu.tailleTitre));
        }

        // La taille du texte est appliquée page par page (AfficherPage)
        contenuText.enableAutoSizing = true;
        contenuText.horizontalAlignment = AlignementTMP(contenu.alignementHorizontal);
        contenuText.verticalAlignment = AlignementTMP(contenu.alignementVertical);
    }

    /// <summary>Taille des boutons et de leur texte (bas de la fenêtre), réglée dans le tutoriel.</summary>
    void AppliquerBoutons(ContenuTutoriel contenu)
    {
        if (boutonContinuer == null) return;
        RectTransform r = (RectTransform)boutonContinuer.transform;
        r.sizeDelta = new Vector2(contenu.largeurBoutons, contenu.hauteurBoutons);
        if (texteBoutonContinuer != null) texteBoutonContinuer.fontSize = contenu.tailleTexteBoutons;
        PlacerNavigation();
    }

    /// <summary>Bouton Précédent (symétrique de Continuer) et indicateur « 1 / 3 » entre les deux.</summary>
    void PlacerNavigation()
    {
        if (boutonContinuer == null) return;
        RectTransform original = (RectTransform)boutonContinuer.transform;

        if (boutonPrecedent != null)
        {
            RectTransform r = (RectTransform)boutonPrecedent.transform;
            r.anchorMin = new Vector2(1f - original.anchorMin.x, original.anchorMin.y);
            r.anchorMax = new Vector2(1f - original.anchorMax.x, original.anchorMax.y);
            r.pivot = new Vector2(1f - original.pivot.x, original.pivot.y);
            r.anchoredPosition = new Vector2(-original.anchoredPosition.x, original.anchoredPosition.y);
            r.sizeDelta = original.sizeDelta;
            TMP_Text texte = boutonPrecedent.GetComponentInChildren<TMP_Text>(true);
            if (texte != null && texteBoutonContinuer != null) texte.fontSize = texteBoutonContinuer.fontSize;
        }

        if (indicateurPage != null)
        {
            RectTransform ri = indicateurPage.rectTransform;
            ri.anchorMin = ri.anchorMax = new Vector2(0.5f, 0f);
            ri.pivot = new Vector2(0.5f, original.pivot.y);
            ri.sizeDelta = new Vector2(LargeurIndicateurPage, original.sizeDelta.y);
            ri.anchoredPosition = new Vector2(0f, original.anchoredPosition.y);
            if (texteBoutonContinuer != null) indicateurPage.fontSize = texteBoutonContinuer.fontSize;
        }
    }

    void AppliquerTailleFenetre(ContenuTutoriel contenu)
    {
        // Calculée depuis l'écran plutôt que lue sur le canvas, qui peut ne pas être encore à jour
        Vector2 tailleCanvas = TailleCanvas(Screen.width / (float)Mathf.Max(1, Screen.height));
        Vector2 taille = TailleFenetre(contenu, tailleCanvas, tailleSansMedia, pourcentAvecMedia);
        panneau.sizeDelta = taille;
        if (zoneDescription == null) return;

        ZoneDescription(contenu, taille, descriptionOrigine).Appliquer(zoneDescription);
    }

    void DisposerTexteEtMedia(PageTutoriel page, bool aTexte, bool aMedia)
    {
        if (aMedia) CreerZoneMedia();
        Ancrage media, texte;
        CalculerDisposition(page, aTexte, aMedia, texteOffsetMin, texteOffsetMax, out media, out texte);
        texte.Appliquer(contenuText.rectTransform);
        if (aMedia) media.Appliquer(zoneMedia);
    }

    static void Placer(RectTransform r, Vector2 ancreMin, Vector2 ancreMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        new Ancrage(ancreMin, ancreMax, offsetMin, offsetMax).Appliquer(r);
    }

    // ------------------------------------------------------------ calcul de mise en page
    // (partagé avec l'aperçu de l'Inspector, pour qu'il corresponde au jeu)

    public struct Ancrage
    {
        public Vector2 ancreMin, ancreMax, offsetMin, offsetMax;

        public Ancrage(Vector2 ancreMin, Vector2 ancreMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            this.ancreMin = ancreMin;
            this.ancreMax = ancreMax;
            this.offsetMin = offsetMin;
            this.offsetMax = offsetMax;
        }

        public static Ancrage De(RectTransform r)
        {
            return new Ancrage(r.anchorMin, r.anchorMax, r.offsetMin, r.offsetMax);
        }

        public void Appliquer(RectTransform r)
        {
            r.anchorMin = ancreMin;
            r.anchorMax = ancreMax;
            r.offsetMin = offsetMin;
            r.offsetMax = offsetMax;
        }
    }

    /// <summary>Taille du canvas (en unités UI) pour un écran de proportions largeur / hauteur données.</summary>
    public static Vector2 TailleCanvas(float ratioEcran)
    {
        // CanvasScaler « Scale With Screen Size », mélange 0,5 : échelle = √((L/600)·(H/400))
        float hauteur = Mathf.Sqrt(ResolutionReference.x * ResolutionReference.y / ratioEcran);
        return new Vector2(hauteur * ratioEcran, hauteur);
    }

    public static float HauteurTitre(float tailleTitre)
    {
        return Mathf.Max(32f, tailleTitre * 2f);
    }

    public static Vector2 TailleFenetre(ContenuTutoriel contenu, Vector2 tailleCanvas, Vector2 tailleSansMedia, Vector2 pourcentAvecMedia)
    {
        Vector2 taille;
        if (!contenu.tailleAutomatique)
            taille = new Vector2(tailleCanvas.x * contenu.largeurPourcent, tailleCanvas.y * contenu.hauteurPourcent) / 100f;
        else if (contenu.AUnMedia())
            taille = new Vector2(tailleCanvas.x * pourcentAvecMedia.x, tailleCanvas.y * pourcentAvecMedia.y) / 100f;
        else
            taille = tailleSansMedia;
        return new Vector2(Mathf.Min(taille.x, tailleCanvas.x), Mathf.Min(taille.y, tailleCanvas.y));
    }

    /// <summary>
    /// Zone de description. Taille d'origine pour un tutoriel simple ; sinon elle remplit
    /// l'espace entre le titre et le bouton.
    /// </summary>
    public static Ancrage ZoneDescription(ContenuTutoriel contenu, Vector2 taille, Ancrage origine)
    {
        float bas = HauteurZoneBas(contenu) / taille.y;
        if (contenu.tailleAutomatique && !contenu.AUnMedia())
        {
            // Taille d'origine, sauf si des boutons plus hauts empiètent sur le texte : on le remonte
            if (bas <= origine.ancreMin.y) return origine;
            return new Ancrage(new Vector2(origine.ancreMin.x, bas),
                new Vector2(origine.ancreMax.x, Mathf.Max(bas + 0.05f, origine.ancreMax.y)),
                origine.offsetMin, origine.offsetMax);
        }
        float haut = (MargeHautTitre + HauteurTitre(contenu.tailleTitre) + EspaceSousTitre) / taille.y;
        return new Ancrage(new Vector2(origine.ancreMin.x, bas), new Vector2(origine.ancreMax.x, Mathf.Max(bas + 0.05f, 1f - haut)),
            origine.offsetMin, origine.offsetMax);
    }

    /// <summary>Place le média et le texte dans la zone de description selon la page.</summary>
    public static void CalculerDisposition(PageTutoriel page, bool aTexte, bool aMedia,
        Vector2 texteOffsetMin, Vector2 texteOffsetMax, out Ancrage media, out Ancrage texte)
    {
        media = new Ancrage(Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        texte = new Ancrage(Vector2.zero, Vector2.one, texteOffsetMin, texteOffsetMax);
        if (!aMedia) return;

        const float marge = 8f;
        float t = aTexte ? Mathf.Clamp(page.tailleMedia, 0.2f, 0.8f) : 1f;
        DispositionMedia disposition = aTexte ? page.disposition : DispositionMedia.Haut;

        switch (disposition)
        {
            case DispositionMedia.Gauche:
                media = new Ancrage(Vector2.zero, new Vector2(t, 1f), new Vector2(marge, marge), new Vector2(-marge * 0.5f, -marge));
                texte = new Ancrage(new Vector2(t, 0f), Vector2.one, new Vector2(marge * 0.5f, texteOffsetMin.y), texteOffsetMax);
                break;
            case DispositionMedia.Droite:
                media = new Ancrage(new Vector2(1f - t, 0f), Vector2.one, new Vector2(marge * 0.5f, marge), new Vector2(-marge, -marge));
                texte = new Ancrage(Vector2.zero, new Vector2(1f - t, 1f), texteOffsetMin, new Vector2(-marge * 0.5f, texteOffsetMax.y));
                break;
            case DispositionMedia.Bas:
                media = new Ancrage(Vector2.zero, new Vector2(1f, t), new Vector2(marge, marge), new Vector2(-marge, -marge * 0.5f));
                texte = new Ancrage(new Vector2(0f, t), Vector2.one, new Vector2(texteOffsetMin.x, marge * 0.5f), texteOffsetMax);
                break;
            default:
                media = new Ancrage(new Vector2(0f, 1f - t), Vector2.one, new Vector2(marge, marge * 0.5f), new Vector2(-marge, -marge));
                texte = new Ancrage(Vector2.zero, new Vector2(1f, 1f - t), texteOffsetMin, new Vector2(texteOffsetMax.x, -marge * 0.5f));
                break;
        }
    }

    public static HorizontalAlignmentOptions AlignementTMP(AlignementHorizontal a)
    {
        switch (a)
        {
            case AlignementHorizontal.Gauche: return HorizontalAlignmentOptions.Left;
            case AlignementHorizontal.Droite: return HorizontalAlignmentOptions.Right;
            case AlignementHorizontal.Justifie: return HorizontalAlignmentOptions.Justified;
            default: return HorizontalAlignmentOptions.Center;
        }
    }

    public static VerticalAlignmentOptions AlignementTMP(AlignementVertical a)
    {
        switch (a)
        {
            case AlignementVertical.Haut: return VerticalAlignmentOptions.Top;
            case AlignementVertical.Bas: return VerticalAlignmentOptions.Bottom;
            default: return VerticalAlignmentOptions.Middle;
        }
    }

    // ------------------------------------------------------------ médias

    void AfficherMedia(PageTutoriel page, bool aMedia)
    {
        if (!aMedia)
        {
            if (zoneMedia != null) zoneMedia.gameObject.SetActive(false);
            ArreterVideo();
            return;
        }

        zoneMedia.gameObject.SetActive(true);
        bool video = page.typeMedia == TypeMedia.Video;
        imageMedia.gameObject.SetActive(!video);
        imageVideo.gameObject.SetActive(video);

        if (video)
        {
            JouerVideo(page);
            return;
        }

        ArreterVideo();
        tempsGif = 0f;
        imageMedia.sprite = page.typeMedia == TypeMedia.Gif ? page.imagesGif[0] : page.image;
    }

    void JouerVideo(PageTutoriel page)
    {
        VideoClip clip = page.video;
        Vector2Int taille = VideoWeb.Taille(clip);
        int largeur = taille.x;
        int hauteur = taille.y;
        if (textureVideo == null || textureVideo.width != largeur || textureVideo.height != hauteur)
        {
            LibererVideo();
            textureVideo = new RenderTexture(largeur, hauteur, 0);
            textureVideo.Create();
        }
        // Image noire tant que la vidéo n'a pas envoyé sa première image
        RenderTexture active = RenderTexture.active;
        RenderTexture.active = textureVideo;
        GL.Clear(true, true, Color.black);
        RenderTexture.active = active;

        imageVideo.texture = textureVideo;
        ratioVideo.aspectRatio = (float)largeur / hauteur;

        lecteurVideo.Stop();
        lecteurVideo.targetTexture = textureVideo;
        VideoWeb.Assigner(lecteurVideo, clip);
        lecteurVideo.isLooping = page.videoEnBoucle;
        lecteurVideo.audioOutputMode = page.videoAvecSon ? VideoAudioOutputMode.Direct : VideoAudioOutputMode.None;
        lecteurVideo.Play();
    }

    void ArreterVideo()
    {
        if (lecteurVideo != null && lecteurVideo.isPlaying) lecteurVideo.Stop();
    }

    void LibererVideo()
    {
        if (lecteurVideo != null) lecteurVideo.targetTexture = null;
        if (textureVideo != null)
        {
            textureVideo.Release();
            Destroy(textureVideo);
            textureVideo = null;
        }
    }

    void CreerZoneMedia()
    {
        if (zoneMedia != null) return;

        Transform parent = zoneDescription != null ? zoneDescription : transform;
        zoneMedia = new GameObject("ZoneMedia", typeof(RectTransform)).GetComponent<RectTransform>();
        zoneMedia.SetParent(parent, false);

        imageMedia = new GameObject("Image", typeof(RectTransform)).AddComponent<Image>();
        imageMedia.rectTransform.SetParent(zoneMedia, false);
        Placer(imageMedia.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        imageMedia.preserveAspect = true;
        imageMedia.raycastTarget = false;

        imageVideo = new GameObject("Video", typeof(RectTransform)).AddComponent<RawImage>();
        imageVideo.rectTransform.SetParent(zoneMedia, false);
        Placer(imageVideo.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        imageVideo.raycastTarget = false;
        ratioVideo = imageVideo.gameObject.AddComponent<AspectRatioFitter>();
        ratioVideo.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        lecteurVideo = zoneMedia.gameObject.AddComponent<VideoPlayer>();
        lecteurVideo.playOnAwake = false;
        lecteurVideo.isLooping = true;
        lecteurVideo.renderMode = VideoRenderMode.RenderTexture;
        lecteurVideo.audioOutputMode = VideoAudioOutputMode.None;
        lecteurVideo.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        lecteurVideo.skipOnDrop = true;
        lecteurVideo.errorReceived += (lecteur, message) =>
            Debug.LogError("[Tutoriel] Vidéo illisible (" + (lecteur.clip != null ? lecteur.clip.name : "?") + ") : " + message, this);
    }

    void CreerNavigation()
    {
        if (boutonPrecedent != null || boutonContinuer == null) return;

        // Copie du bouton Continuer, symétrique par rapport au centre (en bas à gauche)
        GameObject copie = Instantiate(boutonContinuer.gameObject, boutonContinuer.transform.parent, false);
        copie.name = "BoutonPrecedent";
        RectTransform r = (RectTransform)copie.transform;
        RectTransform original = (RectTransform)boutonContinuer.transform;
        r.anchorMin = new Vector2(1f - original.anchorMin.x, original.anchorMin.y);
        r.anchorMax = new Vector2(1f - original.anchorMax.x, original.anchorMax.y);
        r.pivot = new Vector2(1f - original.pivot.x, original.pivot.y);
        r.anchoredPosition = new Vector2(-original.anchoredPosition.x, original.anchoredPosition.y);

        boutonPrecedent = copie.GetComponent<Button>();
        boutonPrecedent.onClick = new Button.ButtonClickedEvent();   // retire l'appel « ClosePopUp » copié
        boutonPrecedent.onClick.AddListener(PagePrecedente);
        TMP_Text texte = copie.GetComponentInChildren<TMP_Text>(true);
        if (texte != null) texte.text = textePrecedent;

        // Indicateur « 1 / 3 » entre les deux boutons
        indicateurPage = new GameObject("IndicateurPage", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        indicateurPage.rectTransform.SetParent(boutonContinuer.transform.parent, false);
        if (texteBoutonContinuer != null) indicateurPage.font = texteBoutonContinuer.font;
        indicateurPage.color = contenuText.color;
        indicateurPage.alignment = TextAlignmentOptions.Center;
        indicateurPage.raycastTarget = false;

        PlacerNavigation();
    }

    // ------------------------------------------------------------ fondu

    CanvasGroup ObtenirGroupeCanvas()
    {
        if (groupeCanvas == null)
        {
            groupeCanvas = GetComponent<CanvasGroup>();
            if (groupeCanvas == null) groupeCanvas = gameObject.AddComponent<CanvasGroup>();
        }
        return groupeCanvas;
    }

    IEnumerator AnimerFondu(float alphaCible, bool fermer)
    {
        float alphaDepart = groupeCanvas.alpha;
        float temps = 0f;
        float duree = Mathf.Max(0f, dureeFondu);
        while (temps < duree)
        {
            temps += Time.unscaledDeltaTime;
            float progression = Mathf.Clamp01(temps / duree);
            groupeCanvas.alpha = Mathf.Lerp(alphaDepart, alphaCible, Mathf.SmoothStep(0f, 1f, progression));
            yield return null;
        }

        groupeCanvas.alpha = alphaCible;
        transition = null;
        if (!fermer)
        {
            groupeCanvas.interactable = true;
            groupeCanvas.blocksRaycasts = true;
            yield break;
        }

        ArreterVideo();
        gameObject.SetActive(false);
        Action callback = onClosed;
        onClosed = null;
        if (callback != null)
            callback();
    }
}
