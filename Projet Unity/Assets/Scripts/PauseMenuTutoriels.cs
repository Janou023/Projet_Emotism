using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Menu pause, partie « Tutoriels » : un bouton ouvre la liste des tutoriels déjà vus (par titre),
/// un clic sur un titre le réaffiche, puis on revient à la liste.
/// Tout est créé par code, dans le style du menu pause (fond de sa fenêtre, titre, boutons copiés de « Continuer »).
/// </summary>
public partial class PauseMenu
{
    Button boutonTutoriels;
    GameObject fenetreTutoriels;
    RectTransform contenuListe;
    RectTransform zoneListe;
    ScrollRect defilementListe;
    GameObject derniereSelectionListe;
    TMP_Text messageListeVide;
    Button boutonRetourTutoriels;
    float hauteurBoutonListe = 50f;
    readonly List<Button> boutonsListe = new List<Button>();
    readonly List<GameObject> enfantsMasquesParListe = new List<GameObject>();

    void CreerBoutonTutoriels()
    {
        if (boutonTutoriels != null || boutonContinuer == null) return;
        boutonTutoriels = CopierBouton(boutonContinuer, boutonContinuer.transform.parent, "Bouton_Tutoriels", "Tutoriels");
        // Juste avant « Paramètres » (ou avant « Quitter la scène » s'il n'y a pas de paramètres)
        Transform suivant = boutonParametres != null ? boutonParametres.transform
            : boutonQuitterScene != null ? boutonQuitterScene.transform : null;
        if (suivant != null && suivant.parent == boutonTutoriels.transform.parent)
            boutonTutoriels.transform.SetSiblingIndex(suivant.GetSiblingIndex());
        Brancher(boutonTutoriels, OuvrirListeTutoriels);
    }

    public void OuvrirListeTutoriels()
    {
        if (etat != Etat.Pause) return;
        CreerFenetreTutoriels();
        if (fenetreTutoriels == null) return;
        RemplirListeTutoriels();
        AllerA(Etat.Tutoriels);
    }

    void RevoirTutoriel(ContenuTutoriel contenu)
    {
        if (etat != Etat.Tutoriels || contenu == null) return;
        AllerA(Etat.TutorielOuvert);
        bool affiche = GestionnaireTutoriels.Instance.RevoirTutoriel(contenu, () =>
        {
            // À la fermeture du tutoriel, retour à la liste (sauf si la pause a été quittée entre-temps)
            if (etat == Etat.TutorielOuvert) AllerA(Etat.Tutoriels);
        });
        if (!affiche) AllerA(Etat.Tutoriels);
    }

    /// <summary>Affiche la fenêtre de la liste (seule dans le panneau pause) ou la masque.</summary>
    void AfficherFenetreTutoriels(bool afficher)
    {
        if (fenetreTutoriels == null || panneauPause == null) return;
        if (afficher)
        {
            panneauPause.SetActive(true);   // garde le fond assombri
            foreach (Transform enfant in panneauPause.transform)
            {
                GameObject g = enfant.gameObject;
                if (g == fenetreTutoriels || !g.activeSelf) continue;
                g.SetActive(false);
                enfantsMasquesParListe.Add(g);
            }
            fenetreTutoriels.SetActive(true);
        }
        else
        {
            fenetreTutoriels.SetActive(false);
            foreach (GameObject g in enfantsMasquesParListe)
                if (g != null) g.SetActive(true);
            enfantsMasquesParListe.Clear();
        }
    }

    GameObject PremierElementListe()
    {
        if (boutonsListe.Count > 0 && boutonsListe[0] != null) return boutonsListe[0].gameObject;
        return boutonRetourTutoriels != null ? boutonRetourTutoriels.gameObject : null;
    }

    void MettreAJourBoutonTutoriels()
    {
        // Un tutoriel déjà ouvert (avant la pause) ne doit pas être remplacé par un autre
        if (boutonTutoriels != null)
            boutonTutoriels.interactable = !GestionnaireTutoriels.Instance.PopUpOuvert;
    }

    // ------------------------------------------------------------ construction

    void RemplirListeTutoriels()
    {
        foreach (Button b in boutonsListe)
            if (b != null) Destroy(b.gameObject);
        boutonsListe.Clear();

        List<ContenuTutoriel> tutoriels = GestionnaireTutoriels.Instance.TutorielsDejaVus();
        foreach (ContenuTutoriel contenu in tutoriels)
        {
            string titre = string.IsNullOrWhiteSpace(contenu.titre) ? contenu.id : contenu.titre;
            Button bouton = CopierBouton(boutonContinuer, contenuListe, "Tutoriel_" + contenu.id, titre);

            LayoutElement taille = bouton.GetComponent<LayoutElement>();
            if (taille == null) taille = bouton.gameObject.AddComponent<LayoutElement>();
            taille.minHeight = taille.preferredHeight = hauteurBoutonListe;
            taille.flexibleWidth = 1f;

            TMP_Text etiquette = bouton.GetComponentInChildren<TMP_Text>(true);
            if (etiquette != null)
            {
                // Les titres longs rétrécissent au lieu de déborder du bouton
                float tailleMax = etiquette.fontSize;
                etiquette.enableAutoSizing = true;
                etiquette.fontSizeMax = tailleMax;
                etiquette.fontSizeMin = Mathf.Min(10f, tailleMax);
            }

            ContenuTutoriel cible = contenu;
            Brancher(bouton, () => RevoirTutoriel(cible));
            boutonsListe.Add(bouton);
        }

        if (messageListeVide != null) messageListeVide.gameObject.SetActive(tutoriels.Count == 0);
        contenuListe.anchoredPosition = Vector2.zero;   // liste remontée en haut
    }

    void CreerFenetreTutoriels()
    {
        if (fenetreTutoriels != null || panneauPause == null || boutonContinuer == null) return;

        Transform fenetrePause = EnfantDirect(panneauPause.transform, boutonContinuer.transform);
        RectTransform rectContinuer = (RectTransform)boutonContinuer.transform;
        hauteurBoutonListe = Mathf.Max(44f, rectContinuer.rect.height);
        float largeurBouton = Mathf.Max(220f, rectContinuer.rect.width);
        const float marge = 24f;

        // Fenêtre (même fond que celle du menu pause)
        fenetreTutoriels = new GameObject("FenetreTutoriels", typeof(RectTransform));
        RectTransform fenetre = (RectTransform)fenetreTutoriels.transform;
        fenetre.SetParent(panneauPause.transform, false);
        PlacerRect(fenetre, new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.9f), Vector2.zero, Vector2.zero);
        Image fond = fenetreTutoriels.AddComponent<Image>();
        Image modeleFond = fenetrePause != null ? fenetrePause.GetComponent<Image>() : null;
        if (modeleFond != null)
        {
            fond.sprite = modeleFond.sprite;
            fond.type = modeleFond.type;
            fond.color = modeleFond.color;
            fond.pixelsPerUnitMultiplier = modeleFond.pixelsPerUnitMultiplier;
        }
        else
        {
            fond.color = new Color(0.9529412f, 0.9411765f, 0.9098039f);
        }

        // Titre (copie du titre du menu pause)
        TMP_Text modeleTitre = TrouverTexte(fenetrePause, "Titre");
        TMP_Text titre = modeleTitre != null
            ? Instantiate(modeleTitre, fenetre)
            : new GameObject("Titre", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        if (modeleTitre == null) titre.rectTransform.SetParent(fenetre, false);
        titre.name = "Titre";
        titre.text = "Tutoriels";
        titre.alignment = TextAlignmentOptions.Center;
        titre.raycastTarget = false;
        float hauteurTitre = Mathf.Max(50f, titre.fontSize * 1.6f);
        PlacerRect(titre.rectTransform, new Vector2(0f, 1f), Vector2.one,
            new Vector2(marge, -marge - hauteurTitre), new Vector2(-marge, -marge));

        // Bouton Retour (en bas)
        boutonRetourTutoriels = CopierBouton(boutonContinuer, fenetre, "Bouton_Retour", "Retour");
        RectTransform retour = (RectTransform)boutonRetourTutoriels.transform;
        retour.anchorMin = retour.anchorMax = new Vector2(0.5f, 0f);
        retour.pivot = new Vector2(0.5f, 0f);
        retour.sizeDelta = new Vector2(largeurBouton, hauteurBoutonListe);
        retour.anchoredPosition = new Vector2(0f, marge);
        Brancher(boutonRetourTutoriels, () => { if (etat == Etat.Tutoriels) AllerA(Etat.Pause); });

        // Zone qui défile, entre le titre et le bouton Retour (la barre de défilement est à sa droite)
        const float largeurBarre = 14f;
        const float ecartBarre = 8f;
        float basListe = marge + hauteurBoutonListe + 16f;
        float hautListe = -marge - hauteurTitre - 12f;
        GameObject objetZone = new GameObject("Liste", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
        RectTransform zone = (RectTransform)objetZone.transform;
        zone.SetParent(fenetre, false);
        PlacerRect(zone, Vector2.zero, Vector2.one,
            new Vector2(marge, basListe), new Vector2(-marge - largeurBarre - ecartBarre, hautListe));
        objetZone.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);   // reçoit le glisser
        zoneListe = zone;

        contenuListe = new GameObject("Contenu", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter))
            .GetComponent<RectTransform>();
        contenuListe.SetParent(zone, false);
        contenuListe.anchorMin = new Vector2(0f, 1f);
        contenuListe.anchorMax = Vector2.one;
        contenuListe.pivot = new Vector2(0.5f, 1f);
        contenuListe.offsetMin = contenuListe.offsetMax = Vector2.zero;
        VerticalLayoutGroup colonne = contenuListe.GetComponent<VerticalLayoutGroup>();
        colonne.spacing = 10f;
        colonne.padding = new RectOffset(4, 4, 4, 4);
        colonne.childControlWidth = true;
        colonne.childControlHeight = true;
        colonne.childForceExpandWidth = true;
        colonne.childForceExpandHeight = false;
        contenuListe.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect defilement = objetZone.GetComponent<ScrollRect>();
        defilement.viewport = zone;
        defilement.content = contenuListe;
        defilement.horizontal = false;
        defilement.vertical = true;
        defilement.movementType = ScrollRect.MovementType.Clamped;
        defilement.scrollSensitivity = 0f;   // la molette est gérée dans MettreAJourDefilementListe
        defilement.verticalScrollbar = CreerBarreDefilement(fenetre, largeurBarre, marge, basListe, hautListe);
        defilement.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;   // masquée si tout tient
        defilementListe = defilement;

        // Message quand aucun tutoriel n'a encore été vu
        messageListeVide = Instantiate(titre, zone);
        messageListeVide.name = "MessageVide";
        messageListeVide.text = "Aucun tutoriel vu pour l'instant.";
        messageListeVide.fontSize = titre.fontSize * 0.6f;
        PlacerRect(messageListeVide.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        fenetreTutoriels.SetActive(false);
    }

    /// <summary>Barre verticale à droite de la liste : rail clair + poignée de la couleur des boutons.</summary>
    Scrollbar CreerBarreDefilement(RectTransform fenetre, float largeur, float marge, float bas, float haut)
    {
        GameObject objetBarre = new GameObject("BarreDefilement", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        RectTransform barre = (RectTransform)objetBarre.transform;
        barre.SetParent(fenetre, false);
        PlacerRect(barre, new Vector2(1f, 0f), Vector2.one, new Vector2(-marge - largeur, bas), new Vector2(-marge, haut));

        Image boutonModele = boutonContinuer.targetGraphic as Image;
        Image rail = objetBarre.GetComponent<Image>();
        rail.color = new Color(0f, 0f, 0f, 0.15f);
        if (boutonModele != null)
        {
            rail.sprite = boutonModele.sprite;
            rail.type = boutonModele.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        }

        RectTransform zoneGlisse = new GameObject("Zone", typeof(RectTransform)).GetComponent<RectTransform>();
        zoneGlisse.SetParent(barre, false);
        PlacerRect(zoneGlisse, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        Image poignee = new GameObject("Poignee", typeof(RectTransform)).AddComponent<Image>();
        poignee.rectTransform.SetParent(zoneGlisse, false);
        PlacerRect(poignee.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        if (boutonModele != null)
        {
            poignee.sprite = boutonModele.sprite;
            poignee.type = boutonModele.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            poignee.color = boutonModele.color;
        }
        else
        {
            poignee.color = new Color(0.89411765f, 0.85882354f, 0.78431374f);
        }

        Scrollbar scrollbar = objetBarre.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = poignee.rectTransform;
        scrollbar.targetGraphic = poignee;
        // Pas de focus clavier sur la barre : les flèches passent d'un tutoriel à l'autre
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        return scrollbar;
    }

    /// <summary>
    /// Appelé à chaque image pendant que la liste est ouverte : molette de la souris,
    /// et la liste suit le bouton sélectionné au clavier / à la manette.
    /// </summary>
    void MettreAJourDefilementListe()
    {
        if (defilementListe == null || contenuListe == null || zoneListe == null) return;
        float debordement = contenuListe.rect.height - zoneListe.rect.height;
        if (debordement <= 0f) return;

        // Molette : un tutoriel par cran
        float molette = 0f;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null) molette = Mouse.current.scroll.ReadValue().y;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Mathf.Approximately(molette, 0f)) molette = Input.mouseScrollDelta.y;
#endif
        if (!Mathf.Approximately(molette, 0f))
        {
            float pas = (hauteurBoutonListe + 10f) / debordement;
            defilementListe.verticalNormalizedPosition =
                Mathf.Clamp01(defilementListe.verticalNormalizedPosition + Mathf.Sign(molette) * pas);
        }

        // Clavier / manette : quand la sélection change, on fait défiler pour la garder visible
        GameObject selection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (selection == derniereSelectionListe) return;
        derniereSelectionListe = selection;
        if (selection == null || !selection.transform.IsChildOf(contenuListe)) return;

        Vector3[] coinsBouton = new Vector3[4];
        Vector3[] coinsZone = new Vector3[4];
        ((RectTransform)selection.transform).GetWorldCorners(coinsBouton);
        zoneListe.GetWorldCorners(coinsZone);
        float basBouton = zoneListe.InverseTransformPoint(coinsBouton[0]).y;
        float hautBouton = zoneListe.InverseTransformPoint(coinsBouton[1]).y;
        float basZone = zoneListe.InverseTransformPoint(coinsZone[0]).y;
        float hautZone = zoneListe.InverseTransformPoint(coinsZone[1]).y;
        float decalage = 0f;
        if (basBouton < basZone) decalage = basZone - basBouton;
        else if (hautBouton > hautZone) decalage = hautZone - hautBouton;
        if (!Mathf.Approximately(decalage, 0f))
            contenuListe.anchoredPosition += new Vector2(0f, decalage);
    }

    // ------------------------------------------------------------ outils

    static Button CopierBouton(Button modele, Transform parent, string nom, string texte)
    {
        Button copie = Instantiate(modele, parent);
        copie.name = nom;
        copie.onClick = new Button.ButtonClickedEvent();   // aucune action copiée depuis le modèle
        TMP_Text etiquette = copie.GetComponentInChildren<TMP_Text>(true);
        if (etiquette != null) etiquette.text = texte;
        copie.gameObject.SetActive(true);
        return copie;
    }

    /// <summary>L'enfant direct de « parent » qui contient « descendant » (ex. la fenêtre du menu pause).</summary>
    static Transform EnfantDirect(Transform parent, Transform descendant)
    {
        Transform t = descendant;
        while (t != null && t.parent != parent) t = t.parent;
        return t;
    }

    static TMP_Text TrouverTexte(Transform racine, string nom)
    {
        if (racine == null) return null;
        foreach (TMP_Text texte in racine.GetComponentsInChildren<TMP_Text>(true))
            if (texte.name == nom) return texte;
        return null;
    }

    static void PlacerRect(RectTransform r, Vector2 ancreMin, Vector2 ancreMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        r.anchorMin = ancreMin;
        r.anchorMax = ancreMax;
        r.offsetMin = offsetMin;
        r.offsetMax = offsetMax;
    }
}
