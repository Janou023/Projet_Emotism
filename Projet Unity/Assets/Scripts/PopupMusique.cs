using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fenêtre affichée une fois au lancement du jeu (menu principal) pour proposer de couper la musique.
/// Le haut-parleur se coche / décoche : le choix est appliqué tout de suite et enregistré
/// dans les réglages (même valeur que « couper la musique » des paramètres).
/// Les textes se modifient dans l'Inspector de ce composant.
/// L'interface est construite par code : il suffit d'ajouter ce composant dans la scène.
/// </summary>
public class PopupMusique : MonoBehaviour
{
    [Header("Textes (modifiables)")]
    public string titre = "Musique";
    [TextArea(2, 5)]
    public string message = "Ce jeu contient de la musique.\nClique sur le haut-parleur si tu veux la couper.\nTu pourras changer ce choix plus tard dans les paramètres.";
    public string texteMusiqueActive = "Musique activée";
    public string texteMusiqueCoupee = "Musique coupée";
    public string texteBouton = "Continuer";

    [Header("Affichage")]
    public TMP_FontAsset police;
    [Tooltip("Vrai : la fenêtre s'affiche à chaque lancement du jeu. Faux : seulement au tout premier lancement.")]
    public bool afficherAChaqueLancement = true;
    public float dureeFondu = 0.25f;

    // Mêmes tons que les autres fenêtres du jeu
    static readonly Color Beige = new Color(0.9490196f, 0.9019608f, 0.8156863f, 1f);
    static readonly Color BeigeFonce = new Color(0.9058824f, 0.854902f, 0.79215693f, 1f);
    static readonly Color Brun = new Color(0.22745098f, 0.18431373f, 0.16470589f, 1f);
    static readonly Color BrunClair = new Color(0.4f, 0.33f, 0.27f, 1f);
    static readonly Color Accent = new Color(0.65882355f, 0.3529412f, 0.1882353f, 1f);
    static readonly Color Vert = new Color(0.38f, 0.66f, 0.4f, 1f);

    const string CleDejaVu = "PopupMusique_DejaVu";

    static bool dejaAfficheCetteSession;
    static Sprite spriteArrondi, spriteHautParleur, spriteHautParleurCoupe;

    GameObject racine;
    CanvasGroup groupe;
    Toggle interrupteur;
    Image icone;
    TMP_Text etat;
    float alpha;
    bool fermeture;

    // Le rechargement du domaine est désactivé dans l'éditeur (Enter Play Mode Options) :
    // sans ça, la valeur statique resterait vraie d'une partie de test à l'autre.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReinitialiserSession()
    {
        dejaAfficheCetteSession = false;
    }

    void Start()
    {
        if (dejaAfficheCetteSession) return;
        if (!afficherAChaqueLancement && PlayerPrefs.GetInt(CleDejaVu, 0) == 1) return;

        dejaAfficheCetteSession = true;
        PlayerPrefs.SetInt(CleDejaVu, 1);
        PlayerPrefs.Save();
        Construire();
    }

    void Update()
    {
        if (groupe == null) return;

        float cible = fermeture ? 0f : 1f;
        alpha = dureeFondu > 0f ? Mathf.MoveTowards(alpha, cible, Time.unscaledDeltaTime / dureeFondu) : cible;
        groupe.alpha = alpha;
        if (fermeture && alpha <= 0f)
        {
            Destroy(racine);
            racine = null;
            groupe = null;
            return;
        }

        if (!fermeture && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            Fermer();
    }

    void OnDestroy()
    {
        if (racine != null) Destroy(racine);
    }

    bool MusiqueCoupee()
    {
        return SettingsManager.Instance != null && SettingsManager.Instance.Data.muteMusic;
    }

    void ChangerMusique(bool musiqueActive)
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.Data.muteMusic = !musiqueActive;
            SettingsManager.Instance.NotifyChanged();
        }
        MettreAJourIcone(musiqueActive);
    }

    void MettreAJourIcone(bool musiqueActive)
    {
        icone.sprite = musiqueActive ? SpriteHautParleur(false) : SpriteHautParleur(true);
        etat.text = musiqueActive ? texteMusiqueActive : texteMusiqueCoupee;
    }

    void Fermer()
    {
        fermeture = true;
        groupe.blocksRaycasts = false;
        groupe.interactable = false;
    }

    // ------------------------------------------------------------ construction de l'interface

    void Construire()
    {
        if (police == null)
        {
            TMP_Text existant = FindAnyObjectByType<TMP_Text>();
            police = existant != null ? existant.font : TMP_Settings.defaultFontAsset;
        }

        racine = new GameObject("PopupMusique");
        Canvas canvas = racine.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 550;
        CanvasScaler scaler = racine.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1366f, 768f);
        scaler.matchWidthOrHeight = 0.5f;
        racine.AddComponent<GraphicRaycaster>();
        groupe = racine.AddComponent<CanvasGroup>();
        groupe.alpha = 0f;

        // Fond assombri qui bloque les clics sur le menu derrière
        Image fond = Creer<Image>("Fond", racine.transform);
        fond.color = new Color(0f, 0f, 0f, 0.6f);
        Etirer(fond.rectTransform);

        Image panneau = Creer<Image>("Panneau", racine.transform);
        panneau.sprite = SpriteArrondi();
        panneau.type = Image.Type.Sliced;
        panneau.color = Beige;
        Outline contour = panneau.gameObject.AddComponent<Outline>();
        contour.effectColor = Accent;
        contour.effectDistance = new Vector2(3f, -3f);
        Placer(panneau.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(640f, 440f), Vector2.zero);

        TMP_Text t = CreerTexte("Titre", panneau.transform, titre, 40f, Brun);
        t.fontStyle = FontStyles.Bold;
        Placer(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(580f, 56f), new Vector2(0f, -46f));

        TMP_Text m = CreerTexte("Message", panneau.transform, message, 24f, BrunClair);
        m.textWrappingMode = TextWrappingModes.Normal;
        Placer(m.rectTransform, new Vector2(0.5f, 1f), new Vector2(560f, 100f), new Vector2(0f, -132f));

        // Haut-parleur à cocher / décocher
        Image caseFond = Creer<Image>("HautParleur", panneau.transform);
        caseFond.sprite = SpriteArrondi();
        caseFond.type = Image.Type.Sliced;
        caseFond.color = BeigeFonce;
        Outline contourCase = caseFond.gameObject.AddComponent<Outline>();
        contourCase.effectColor = Brun;
        contourCase.effectDistance = new Vector2(2f, -2f);
        Placer(caseFond.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(110f, 110f), new Vector2(0f, -20f));

        icone = Creer<Image>("Icone", caseFond.transform);
        icone.preserveAspect = true;
        icone.raycastTarget = false;
        Etirer(icone.rectTransform, new Vector2(12f, 12f), new Vector2(-12f, -12f));

        interrupteur = caseFond.gameObject.AddComponent<Toggle>();
        interrupteur.targetGraphic = caseFond;
        ColorBlock couleurs = interrupteur.colors;
        couleurs.highlightedColor = new Color(1f, 0.97f, 0.9f, 1f);
        couleurs.pressedColor = new Color(0.85f, 0.8f, 0.72f, 1f);
        couleurs.selectedColor = Color.white;
        interrupteur.colors = couleurs;
        interrupteur.isOn = !MusiqueCoupee();
        interrupteur.onValueChanged.AddListener(ChangerMusique);

        etat = CreerTexte("Etat", panneau.transform, "", 22f, Brun);
        Placer(etat.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(400f, 32f), new Vector2(0f, -96f));
        MettreAJourIcone(interrupteur.isOn);

        // Bouton pour fermer
        Image fondBouton = Creer<Image>("BoutonContinuer", panneau.transform);
        fondBouton.sprite = SpriteArrondi();
        fondBouton.type = Image.Type.Sliced;
        fondBouton.color = Vert;
        Placer(fondBouton.rectTransform, new Vector2(0.5f, 0f), new Vector2(220f, 52f), new Vector2(0f, 46f));
        Button bouton = fondBouton.gameObject.AddComponent<Button>();
        bouton.targetGraphic = fondBouton;
        bouton.onClick.AddListener(Fermer);
        TMP_Text texteBtn = CreerTexte("Texte", fondBouton.transform, texteBouton, 26f, Color.white);
        texteBtn.fontStyle = FontStyles.Bold;
        Etirer(texteBtn.rectTransform);
    }

    TMP_Text CreerTexte(string nom, Transform parent, string texte, float taille, Color couleur)
    {
        TextMeshProUGUI t = Creer<TextMeshProUGUI>(nom, parent);
        if (police != null) t.font = police;
        t.text = texte;
        t.fontSize = taille;
        t.color = couleur;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    static T Creer<T>(string nom, Transform parent) where T : Component
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform));
        objet.transform.SetParent(parent, false);
        return objet.AddComponent<T>();
    }

    static void Placer(RectTransform r, Vector2 ancre, Vector2 taille, Vector2 position)
    {
        r.anchorMin = r.anchorMax = ancre;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = taille;
        r.anchoredPosition = position;
    }

    static void Etirer(RectTransform r) { Etirer(r, Vector2.zero, Vector2.zero); }

    static void Etirer(RectTransform r, Vector2 min, Vector2 max)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = min;
        r.offsetMax = max;
    }

    // ------------------------------------------------------------ sprites dessinés par code

    static Sprite SpriteArrondi()
    {
        if (spriteArrondi != null) return spriteArrondi;
        const int taille = 64;
        const float rayon = 16f;
        Texture2D tex = NouvelleTexture(taille);
        Color[] pixels = new Color[taille * taille];
        for (int y = 0; y < taille; y++)
            for (int x = 0; x < taille; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - taille * 0.5f) - (taille * 0.5f - rayon);
                float qy = Mathf.Abs(y + 0.5f - taille * 0.5f) - (taille * 0.5f - rayon);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude
                          + Mathf.Min(Mathf.Max(qx, qy), 0f) - rayon;
                pixels[y * taille + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }
        tex.SetPixels(pixels);
        tex.Apply();
        spriteArrondi = Sprite.Create(tex, new Rect(0, 0, taille, taille), new Vector2(0.5f, 0.5f), 100f,
            0, SpriteMeshType.FullRect, new Vector4(rayon, rayon, rayon, rayon));
        return spriteArrondi;
    }

    /// <summary>Haut-parleur avec ondes (musique active) ou barré d'une croix (musique coupée).</summary>
    static Sprite SpriteHautParleur(bool coupe)
    {
        if (coupe && spriteHautParleurCoupe != null) return spriteHautParleurCoupe;
        if (!coupe && spriteHautParleur != null) return spriteHautParleur;

        const int taille = 128;
        const int sur = 4;   // sur-échantillonnage pour des bords lisses
        Texture2D tex = NouvelleTexture(taille);
        Color[] pixels = new Color[taille * taille];
        for (int y = 0; y < taille; y++)
            for (int x = 0; x < taille; x++)
            {
                int brun = 0, accent = 0;
                for (int sy = 0; sy < sur; sy++)
                    for (int sx = 0; sx < sur; sx++)
                    {
                        float px = x + (sx + 0.5f) / sur;
                        float py = y + (sy + 0.5f) / sur;
                        if (DansHautParleur(px, py)) brun++;
                        else if (coupe ? DansCroix(px, py) : DansOndes(px, py)) accent++;
                    }
                float total = sur * sur;
                float a = (brun + accent) / total;
                Color c = brun >= accent ? Brun : Accent;
                c.a = a;
                pixels[y * taille + x] = c;
            }
        tex.SetPixels(pixels);
        tex.Apply();
        Sprite s = Sprite.Create(tex, new Rect(0, 0, taille, taille), new Vector2(0.5f, 0.5f), 100f);
        if (coupe) spriteHautParleurCoupe = s; else spriteHautParleur = s;
        return s;
    }

    static bool DansHautParleur(float x, float y)
    {
        // Boîtier
        if (x >= 14f && x <= 40f && y >= 48f && y <= 80f) return true;
        // Pavillon (trapèze qui s'élargit vers la droite)
        if (x >= 40f && x <= 68f)
        {
            float t = (x - 40f) / 28f;
            float demi = Mathf.Lerp(16f, 44f, t);
            return Mathf.Abs(y - 64f) <= demi;
        }
        return false;
    }

    static bool DansOndes(float x, float y)
    {
        float dx = x - 68f, dy = y - 64f;
        if (dx <= 6f) return false;
        float angle = Mathf.Abs(Mathf.Atan2(dy, dx)) * Mathf.Rad2Deg;
        if (angle > 48f) return false;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        return Mathf.Abs(d - 22f) <= 4.5f || Mathf.Abs(d - 42f) <= 4.5f;
    }

    static bool DansCroix(float x, float y)
    {
        float dx = x - 96f, dy = y - 64f;
        if (Mathf.Abs(dx) > 20f || Mathf.Abs(dy) > 20f) return false;
        return Mathf.Abs(dx - dy) <= 6.5f || Mathf.Abs(dx + dy) <= 6.5f;
    }

    static Texture2D NouvelleTexture(int taille)
    {
        Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }
}
