using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bulle « Appuie sur [E] ou [clic gauche] pour interagir » affichée en fondu au-dessus d'un PNJ
/// quand le joueur est assez près pour lancer son dialogue (même distance que le DialogueTrigger).
/// L'interface est construite par code : il suffit d'ajouter ce composant à côté du DialogueTrigger.
/// </summary>
[RequireComponent(typeof(DialogueTrigger))]
public class IndicationInteraction : MonoBehaviour
{
    [Header("Texte")]
    public string texteAvant = "Appuie sur";
    public string texteMilieu = "ou";
    public string texteApres = "pour interagir";
    public TMP_FontAsset police;

    [Header("Affichage")]
    [Tooltip("Espace entre le haut du PNJ et la bulle, en unités du monde.")]
    public float margeAuDessus = 0.3f;
    public float dureeFondu = 0.25f;

    // Mêmes tons que les fenêtres du jeu (menu Pause, réglages)
    static readonly Color Beige = new Color(0.9490196f, 0.9019608f, 0.8156863f, 0.95f);
    static readonly Color BeigeFonce = new Color(0.9058824f, 0.854902f, 0.79215693f, 1f);
    static readonly Color Brun = new Color(0.22745098f, 0.18431373f, 0.16470589f, 1f);
    static readonly Color Accent = new Color(0.65882355f, 0.3529412f, 0.1882353f, 1f);
    static readonly Color Creme = new Color(1f, 0.98f, 0.94f, 1f);

    static Sprite spriteArrondi;
    static Sprite spriteSouris;

    DialogueTrigger declencheur;
    SpriteRenderer rendu;
    Canvas canvas;
    RectTransform racineCanvas;
    RectTransform bulle;
    CanvasGroup groupe;
    float alpha;

    void Start()
    {
        declencheur = GetComponent<DialogueTrigger>();
        rendu = GetComponent<SpriteRenderer>();
        Construire();
        groupe.alpha = 0f;
    }

    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }

    void LateUpdate()
    {
        if (groupe == null) return;

        float cible = declencheur != null && declencheur.PeutInteragir() ? 1f : 0f;
        alpha = dureeFondu > 0f
            ? Mathf.MoveTowards(alpha, cible, Time.unscaledDeltaTime / dureeFondu)
            : cible;
        groupe.alpha = alpha;

        bool visible = alpha > 0f;
        if (bulle.gameObject.activeSelf != visible) bulle.gameObject.SetActive(visible);
        if (visible) Placer();
    }

    /// <summary>Place la bulle au-dessus de la tête du PNJ, sans sortir de l'écran.</summary>
    void Placer()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 haut = rendu != null
            ? new Vector3(rendu.bounds.center.x, rendu.bounds.max.y, transform.position.z)
            : transform.position;
        Vector3 ecran = cam.WorldToScreenPoint(haut + Vector3.up * margeAuDessus);
        if (ecran.z < 0f) return;

        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(racineCanvas, ecran, null, out local);

        Vector2 demiCanvas = racineCanvas.rect.size * 0.5f;
        Vector2 taille = bulle.rect.size;
        const float bord = 12f;
        local.x = Mathf.Clamp(local.x, -demiCanvas.x + taille.x * 0.5f + bord, demiCanvas.x - taille.x * 0.5f - bord);
        local.y = Mathf.Clamp(local.y, -demiCanvas.y + bord, demiCanvas.y - taille.y - bord);
        bulle.anchoredPosition = local;
    }

    // ------------------------------------------------------------ construction de l'interface

    void Construire()
    {
        if (police == null)
        {
            TMP_Text existant = FindAnyObjectByType<TMP_Text>();
            police = existant != null ? existant.font : TMP_Settings.defaultFontAsset;
        }

        GameObject objetCanvas = new GameObject("IndicationInteraction_" + name);
        canvas = objetCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = objetCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1366f, 768f);
        scaler.matchWidthOrHeight = 0.5f;
        racineCanvas = (RectTransform)objetCanvas.transform;

        // Bulle beige arrondie, bordure brune, ancrée par le bas au-dessus du PNJ
        Image fond = Creer<Image>("Bulle", racineCanvas);
        fond.sprite = SpriteArrondi();
        fond.type = Image.Type.Sliced;
        fond.color = Beige;
        fond.raycastTarget = false;
        Outline contour = fond.gameObject.AddComponent<Outline>();
        contour.effectColor = Accent;
        contour.effectDistance = new Vector2(2f, -2f);
        bulle = fond.rectTransform;
        bulle.anchorMin = bulle.anchorMax = new Vector2(0.5f, 0.5f);
        bulle.pivot = new Vector2(0.5f, 0f);

        groupe = fond.gameObject.AddComponent<CanvasGroup>();
        groupe.blocksRaycasts = false;
        groupe.interactable = false;

        HorizontalLayoutGroup ligne = fond.gameObject.AddComponent<HorizontalLayoutGroup>();
        ligne.padding = new RectOffset(22, 22, 12, 12);
        ligne.spacing = 10f;
        ligne.childAlignment = TextAnchor.MiddleCenter;
        ligne.childControlWidth = ligne.childControlHeight = true;
        ligne.childForceExpandWidth = ligne.childForceExpandHeight = false;
        ContentSizeFitter ajustement = fond.gameObject.AddComponent<ContentSizeFitter>();
        ajustement.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        ajustement.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        CreerTexte(bulle, texteAvant);
        CreerToucheE(bulle);
        CreerTexte(bulle, texteMilieu);
        CreerIconeSouris(bulle);
        CreerTexte(bulle, texteApres);

        bulle.gameObject.SetActive(false);
    }

    void CreerTexte(Transform parent, string texte)
    {
        TextMeshProUGUI t = Creer<TextMeshProUGUI>("Texte", parent);
        if (police != null) t.font = police;
        t.text = texte;
        t.fontSize = 26f;
        t.color = Brun;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
    }

    void CreerToucheE(Transform parent)
    {
        Image touche = Creer<Image>("ToucheE", parent);
        touche.sprite = SpriteArrondi();
        touche.type = Image.Type.Sliced;
        touche.color = BeigeFonce;
        touche.raycastTarget = false;
        Outline contour = touche.gameObject.AddComponent<Outline>();
        contour.effectColor = Brun;
        contour.effectDistance = new Vector2(2f, -2f);
        FixerTaille(touche.gameObject, 40f, 40f);

        TextMeshProUGUI lettre = Creer<TextMeshProUGUI>("Lettre", touche.transform);
        if (police != null) lettre.font = police;
        lettre.text = "E";
        lettre.fontSize = 26f;
        lettre.fontStyle = FontStyles.Bold;
        lettre.color = Brun;
        lettre.alignment = TextAlignmentOptions.Center;
        lettre.raycastTarget = false;
        RectTransform r = lettre.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    void CreerIconeSouris(Transform parent)
    {
        Image souris = Creer<Image>("ClicGauche", parent);
        souris.sprite = SpriteSouris();
        souris.preserveAspect = true;
        souris.raycastTarget = false;
        FixerTaille(souris.gameObject, 30f, 44f);
    }

    static void FixerTaille(GameObject objet, float largeur, float hauteur)
    {
        LayoutElement l = objet.AddComponent<LayoutElement>();
        l.preferredWidth = l.minWidth = largeur;
        l.preferredHeight = l.minHeight = hauteur;
    }

    static T Creer<T>(string nom, Transform parent) where T : Component
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform));
        objet.transform.SetParent(parent, false);
        return objet.AddComponent<T>();
    }

    // ------------------------------------------------------------ sprites dessinés par code

    /// <summary>Rectangle blanc aux coins arrondis, découpé en 9 pour s'étirer proprement.</summary>
    static Sprite SpriteArrondi()
    {
        if (spriteArrondi != null) return spriteArrondi;
        const int taille = 64;
        const float rayon = 16f;
        Texture2D tex = NouvelleTexture(taille, taille);
        Color[] pixels = new Color[taille * taille];
        for (int y = 0; y < taille; y++)
            for (int x = 0; x < taille; x++)
            {
                float d = DistanceRectArrondi(x + 0.5f, y + 0.5f, taille, taille, rayon);
                pixels[y * taille + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }
        tex.SetPixels(pixels);
        tex.Apply();
        spriteArrondi = Sprite.Create(tex, new Rect(0, 0, taille, taille), new Vector2(0.5f, 0.5f), 100f,
            0, SpriteMeshType.FullRect, new Vector4(rayon, rayon, rayon, rayon));
        return spriteArrondi;
    }

    /// <summary>Souris vue de dessus, bouton gauche colorié.</summary>
    static Sprite SpriteSouris()
    {
        if (spriteSouris != null) return spriteSouris;
        const int l = 60, h = 88;
        const float epaisseur = 5f;
        float milieu = l * 0.5f;
        float ligneBoutons = h * 0.55f;   // depuis le bas : les boutons sont au-dessus
        Texture2D tex = NouvelleTexture(l, h);
        Color[] pixels = new Color[l * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < l; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = DistanceRectArrondi(px, py, l, h, l * 0.5f - 1f);
                if (d > 0.5f) { pixels[y * l + x] = Color.clear; continue; }

                bool bord = d > -epaisseur;
                bool separationH = Mathf.Abs(py - ligneBoutons) < epaisseur * 0.5f;
                bool separationV = py > ligneBoutons && Mathf.Abs(px - milieu) < epaisseur * 0.5f;
                bool boutonGauche = py > ligneBoutons && px < milieu;

                Color c = bord || separationH || separationV ? Brun : boutonGauche ? Accent : Creme;
                c.a = Mathf.Clamp01(0.5f - d);
                pixels[y * l + x] = c;
            }
        tex.SetPixels(pixels);
        tex.Apply();
        spriteSouris = Sprite.Create(tex, new Rect(0, 0, l, h), new Vector2(0.5f, 0.5f), 100f);
        return spriteSouris;
    }

    static Texture2D NouvelleTexture(int l, int h)
    {
        Texture2D tex = new Texture2D(l, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    /// <summary>Distance signée au bord d'un rectangle arrondi de taille l×h (négative à l'intérieur).</summary>
    static float DistanceRectArrondi(float x, float y, float l, float h, float rayon)
    {
        float qx = Mathf.Abs(x - l * 0.5f) - (l * 0.5f - rayon);
        float qy = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - rayon);
        float exterieur = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
        return exterieur + Mathf.Min(Mathf.Max(qx, qy), 0f) - rayon;
    }
}
