using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Fenêtre « Comment t'appelles-tu ? » affichée au début d'une nouvelle partie.
/// Elle est construite par code (aucun objet à ajouter dans la scène).
/// Le prénom est enregistré dans la sauvegarde puis utilisé dans tous les dialogues (voir NomJoueur).
/// Usage : DemandeNomJoueur.Afficher(() => ...suite du jeu...);
/// </summary>
public class DemandeNomJoueur : MonoBehaviour
{
    static DemandeNomJoueur ouverte;

    TMP_InputField champ;
    Button boutonValider;
    Action apresValidation;
    TMP_FontAsset police;

    /// <summary>Ouvre la fenêtre. « apresValidation » est appelée quand le joueur a validé un prénom.</summary>
    public static void Afficher(Action apresValidation, string prenomPropose = "")
    {
        if (ouverte != null) return;

        GameObject racine = new GameObject("DemandeNomJoueur");
        DemandeNomJoueur fenetre = racine.AddComponent<DemandeNomJoueur>();
        fenetre.apresValidation = apresValidation;
        fenetre.Construire(prenomPropose);
        ouverte = fenetre;
    }

    void OnDestroy()
    {
        if (ouverte == this) ouverte = null;
    }

    void Construire(string prenomPropose)
    {
        // Même police que le reste de l'interface si possible
        TMP_Text existant = FindAnyObjectByType<TMP_Text>();
        police = existant != null ? existant.font : TMP_Settings.defaultFontAsset;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1366f, 768f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // Fond assombri qui bloque les clics sur le menu derrière
        Image fond = Creer<Image>("Fond", transform);
        fond.color = new Color(0f, 0f, 0f, 0.7f);
        Etirer(fond.rectTransform);

        Image panneau = Creer<Image>("Panneau", transform);
        panneau.color = new Color(0.98f, 0.95f, 0.88f, 1f);
        Centrer(panneau.rectTransform, new Vector2(620f, 330f), Vector2.zero);

        TMP_Text titre = CreerTexte("Titre", panneau.transform, "Comment t'appelles-tu ?", 38f,
            new Color(0.2f, 0.15f, 0.1f, 1f));
        Ancrer(titre.rectTransform, new Vector2(0.5f, 1f), new Vector2(560f, 60f), new Vector2(0f, -50f));

        TMP_Text aide = CreerTexte("Aide", panneau.transform,
            "Ton prénom apparaîtra dans les dialogues.", 22f, new Color(0.4f, 0.33f, 0.27f, 1f));
        Ancrer(aide.rectTransform, new Vector2(0.5f, 1f), new Vector2(560f, 36f), new Vector2(0f, -100f));

        // Champ de saisie
        Image fondChamp = Creer<Image>("Saisie", panneau.transform);
        fondChamp.color = Color.white;
        Ancrer(fondChamp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(460f, 56f), new Vector2(0f, -10f));
        // Le champ est ajouté sur un objet inactif : TMP_InputField crée sa barre (caret) dans OnEnable,
        // et il lui faut déjà textComponent/textViewport à ce moment-là. On l'active après la configuration.
        fondChamp.gameObject.SetActive(false);
        champ = fondChamp.gameObject.AddComponent<TMP_InputField>();
        champ.targetGraphic = fondChamp;

        RectTransform zoneTexte = Creer<RectTransform>("Zone", fondChamp.transform);
        zoneTexte.gameObject.AddComponent<RectMask2D>();
        Etirer(zoneTexte, new Vector2(14f, 6f), new Vector2(-14f, -6f));

        TMP_Text texte = CreerTexte("Texte", zoneTexte, "", 30f, new Color(0.1f, 0.1f, 0.1f, 1f));
        texte.alignment = TextAlignmentOptions.Left;
        Etirer(texte.rectTransform);
        TMP_Text indication = CreerTexte("Indication", zoneTexte, "Ton prénom", 30f,
            new Color(0.5f, 0.5f, 0.5f, 1f));
        indication.fontStyle = FontStyles.Italic;
        indication.alignment = TextAlignmentOptions.Left;
        Etirer(indication.rectTransform);

        champ.textViewport = zoneTexte;
        champ.textComponent = texte;
        champ.placeholder = indication;
        champ.characterLimit = NomJoueur.LongueurMax;
        champ.lineType = TMP_InputField.LineType.SingleLine;
        // Barre clignotante bien visible (sinon le joueur ne sait pas qu'il peut écrire)
        champ.caretWidth = 3;
        champ.caretBlinkRate = 0.85f;
        champ.customCaretColor = true;
        champ.caretColor = new Color(0.1f, 0.1f, 0.1f, 1f);
        champ.selectionColor = new Color(0.38f, 0.66f, 0.4f, 0.5f);
        fondChamp.gameObject.SetActive(true);
        champ.text = NomJoueur.Nettoyer(prenomPropose);
        champ.onValueChanged.AddListener(_ => MettreAJourBouton());
        champ.onSubmit.AddListener(_ => Valider());

        boutonValider = CreerBouton("BoutonValider", panneau.transform, "Valider",
            new Color(0.38f, 0.66f, 0.4f, 1f), new Vector2(220f, 52f), new Vector2(0f, -115f));
        boutonValider.onClick.AddListener(Valider);

        MettreAJourBouton();

        // S'assure qu'un EventSystem existe (il est normalement présent dans le menu)
        if (EventSystem.current == null)
            Debug.LogWarning("[DemandeNomJoueur] Aucun EventSystem dans la scène : la saisie ne répondra pas.");
        else
            EventSystem.current.SetSelectedGameObject(champ.gameObject);
        champ.ActivateInputField();
        StartCoroutine(ReactiverChamp());
    }

    // Le focus est souvent perdu dans la frame de création (surtout en WebGL) : on le redonne ensuite.
    System.Collections.IEnumerator ReactiverChamp()
    {
        yield return null;
        yield return null;
        if (champ == null) yield break;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(champ.gameObject);
        champ.Select();
        champ.ActivateInputField();
        champ.MoveTextEnd(false);
    }

    void MettreAJourBouton()
    {
        if (boutonValider != null)
            boutonValider.interactable = NomJoueur.Nettoyer(champ.text).Length > 0;
    }

    void Valider()
    {
        if (!NomJoueur.Definir(champ.text))
        {
            champ.ActivateInputField();
            return;
        }

        Action suite = apresValidation;
        apresValidation = null;
        Destroy(gameObject);
        if (suite != null) suite();
    }

    // ------------------------------------------------------------ outils de construction

    T Creer<T>(string nom, Transform parent) where T : Component
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform));
        objet.transform.SetParent(parent, false);
        return typeof(T) == typeof(RectTransform)
            ? (T)(Component)objet.transform
            : objet.AddComponent<T>();
    }

    TMP_Text CreerTexte(string nom, Transform parent, string contenu, float taille, Color couleur)
    {
        TextMeshProUGUI texte = Creer<TextMeshProUGUI>(nom, parent);
        if (police != null) texte.font = police;
        texte.text = contenu;
        texte.fontSize = taille;
        texte.color = couleur;
        texte.alignment = TextAlignmentOptions.Center;
        texte.raycastTarget = false;
        texte.textWrappingMode = TextWrappingModes.Normal;
        return texte;
    }

    Button CreerBouton(string nom, Transform parent, string libelle, Color couleur, Vector2 taille, Vector2 decalage)
    {
        Image image = Creer<Image>(nom, parent);
        image.color = couleur;
        Button bouton = image.gameObject.AddComponent<Button>();
        bouton.targetGraphic = image;
        Ancrer(image.rectTransform, new Vector2(0.5f, 0.5f), taille, decalage);

        TMP_Text etiquette = CreerTexte("Texte", image.transform, libelle, 28f, Color.white);
        Etirer(etiquette.rectTransform);
        return bouton;
    }

    static void Etirer(RectTransform rect)
    {
        Etirer(rect, Vector2.zero, Vector2.zero);
    }

    static void Etirer(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    static void Centrer(RectTransform rect, Vector2 taille, Vector2 position)
    {
        Ancrer(rect, new Vector2(0.5f, 0.5f), taille, position);
    }

    static void Ancrer(RectTransform rect, Vector2 ancre, Vector2 taille, Vector2 position)
    {
        rect.anchorMin = ancre;
        rect.anchorMax = ancre;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = taille;
        rect.anchoredPosition = position;
    }
}
