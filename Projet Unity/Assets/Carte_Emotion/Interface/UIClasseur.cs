using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UIClasseur : MonoBehaviour
{
    const int OrdreCanvasInspection = 120;

    [Header("Données")]
    public ClasseurEmotions classeurData;

    [Header("Liste des Cartes")]
    [Tooltip("Source des rectos, versos et illustrations affichées au clic. Modifie les éléments de cette liste dans l'Inspector du prefab ClasseurEmotions.")]
    public CarteEmotion[] toutesLesCartes = new CarteEmotion[5];

    [Header("Slots UI (8 boutons de cartes)")]
    public Image[] slotImages = new Image[8];

    [Header("Panneau de Zoom")]
    public GameObject inspectionPanel;
    public Image enlargedCardImage;

    [Header("Conteneur Principal")]
    public GameObject binderPanel;

    [Header("Positions du carnet")]
    public bool centrerEnModeSelection = true;
    public Vector2 positionSelection;
    public bool definirPositionConsultation;
    public Vector2 positionConsultation;
    [Range(0.5f, 0.9f)] public float positionHorizontaleSelection = 0.76f;
    [Range(0.5f, 0.9f)] public float positionVerticaleSelection = 0.58f;
    [Range(0.1f, 1f)] public float echelleSelectionCompacte = 0.6f;

    [Header("Couleurs")]
    public Color emptySlotColor = new Color(0.85f, 0.85f, 0.85f, 0.4f);

    RectTransform binderRect;
    Vector2 positionInitiale;
    Vector3 echelleInitiale;
    Vector2 ancreMinInitiale;
    Vector2 ancreMaxInitiale;
    Vector2 pivotInitial;
    GameObject fondAssombrissant;
    Canvas canvasCarnet;
    CanvasGroup groupeCanvas;
    CarteEmotion carteGlissee;
    bool depotAccepte;
    bool tutorielCarnetTraite;

    void Awake()
    {
        if (binderPanel != null)
        {
            binderRect = binderPanel.GetComponent<RectTransform>();
            if (binderRect != null)
            {
                positionInitiale = binderRect.anchoredPosition;
                echelleInitiale = binderRect.localScale;
                ancreMinInitiale = binderRect.anchorMin;
                ancreMaxInitiale = binderRect.anchorMax;
                pivotInitial = binderRect.pivot;
            }
            Transform fond = ChercherEnfant(binderPanel.transform, "BackgroundDimmer");
            fondAssombrissant = fond != null ? fond.gameObject : null;
        }
        canvasCarnet = GetComponent<Canvas>();
        groupeCanvas = GetComponent<CanvasGroup>();
        if (canvasCarnet != null && groupeCanvas == null)
            groupeCanvas = canvasCarnet.gameObject.AddComponent<CanvasGroup>();
    }

    void Start()
    {
        if (classeurData != null)
        {
            classeurData.InitialiserCartesDeDepart();
            classeurData.Restaurer(toutesLesCartes);

            CompteurCartes[] compteurs = FindObjectsByType<CompteurCartes>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (CompteurCartes compteur in compteurs)
            {
                if (compteur.classeur == classeurData)
                    compteur.Rafraichir();
            }
        }

        SetupButtonListeners();
        ConfigurerBoutonClasseur();
        RafraichirUI();
    }

    void ConfigurerBoutonClasseur()
    {
        if (FindAnyObjectByType<DialogueUIBootstrap>() != null) return;

        Button bouton = null;
        Button[] boutons = FindObjectsByType<Button>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Button candidat in boutons)
        {
            if (candidat.gameObject.name != "BtnClasseur") continue;
            bouton = candidat;
            break;
        }
        if (bouton == null) return;

        bouton.onClick.RemoveListener(OuvrirDepuisBouton);
        bouton.onClick.AddListener(OuvrirDepuisBouton);
    }

    void OuvrirDepuisBouton()
    {
        DefiController defi = FindAnyObjectByType<DefiController>();
        if (defi != null)
        {
            defi.OuvrirClasseur();
            return;
        }

        Ouvrir();
    }

    private void SetupButtonListeners()
    {
        for (int i = 0; i < slotImages.Length; i++)
        {
            if (slotImages[i] == null) continue;

            Button btn = slotImages[i].GetComponent<Button>();
            if (btn != null)
            {
                int index = i;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnCardClicked(index));
            }
        }
    }

    // --- Mode sélection (question « quelle émotion ? » dans un défi) ---
    private bool modeSelection;
    private bool selectionCompacte;
    private System.Action<CarteEmotion> surCarteChoisie;

    public bool EstOuvert { get { return binderPanel != null && binderPanel.activeSelf; } }
    public bool EstEnModeSelection { get { return modeSelection; } }

    // Ouverture simple (boutons de la scène) : consultation des cartes
    public void Ouvrir()
    {
        Ouvrir(false, null);
    }

    // modeSelection = true : cliquer sur une carte possédée la renvoie à onChoisie, puis ferme le classeur
    public void Ouvrir(bool modeSelection, System.Action<CarteEmotion> onChoisie = null)
    {
        Ouvrir(modeSelection, onChoisie, false);
    }

    public void OuvrirSelectionCompacte(System.Action<CarteEmotion> onChoisie)
    {
        Ouvrir(true, onChoisie, true);
    }

    public void BasculerTailleSelection()
    {
        if (!modeSelection || binderPanel == null || !binderPanel.activeSelf) return;
        Ouvrir(true, surCarteChoisie, !selectionCompacte);
    }

    // Appelé par l'historique : le carnet de consultation se ferme, le carnet de sélection
    // (question en cours) est seulement masqué le temps de lire l'historique.
    public void CederLaPlaceALHistorique(bool historiqueOuvert)
    {
        if (canvasCarnet == null) canvasCarnet = GetComponent<Canvas>();
        if (historiqueOuvert && EstOuvert && !modeSelection) Fermer(false);
        if (canvasCarnet != null) canvasCarnet.enabled = !historiqueOuvert;
        if (binderPanel != null)
        {
            CanvasGroup groupe = binderPanel.GetComponent<CanvasGroup>();
            if (groupe == null) groupe = binderPanel.AddComponent<CanvasGroup>();
            groupe.alpha = historiqueOuvert ? 0f : 1f;
            groupe.blocksRaycasts = !historiqueOuvert;
            groupe.interactable = !historiqueOuvert;
        }
    }

    void Ouvrir(bool modeSelection, System.Action<CarteEmotion> onChoisie, bool compacte)
    {
        DialogueHistory historique = FindAnyObjectByType<DialogueHistory>();
        if (historique != null && historique.IsOpen) historique.Toggle();
        // Une demande d'ouverture en consultation pendant un placement agrandit le
        // carnet déjà ouvert sans perdre son callback ni son mode glisser-déposer.
        if (this.modeSelection && binderPanel != null && binderPanel.activeSelf && !modeSelection)
        {
            Ouvrir(true, surCarteChoisie, false);
            return;
        }

        if (!modeSelection && !tutorielCarnetTraite)
        {
            tutorielCarnetTraite = true;
            bool popupAffiche = GestionnaireTutoriels.Instance.AfficherAideCarnet(
                () => Ouvrir(false, null, compacte));
            if (popupAffiche) return;
        }

        if (binderPanel == null)
        {
            Debug.LogError("UIClasseur : Binder Panel n'est pas assigné dans l'Inspector.");
            return;
        }

        this.modeSelection = modeSelection;
        selectionCompacte = modeSelection && compacte;
        surCarteChoisie = onChoisie;
        if (canvasCarnet == null) canvasCarnet = GetComponent<Canvas>();
        if (canvasCarnet != null)
        {
            canvasCarnet.overrideSorting = true;
            canvasCarnet.sortingOrder = modeSelection ? 20 : 35;
        }
        if (binderRect == null && binderPanel != null)
            binderRect = binderPanel.GetComponent<RectTransform>();
        if (binderRect != null)
        {
            binderRect.localScale = echelleInitiale;
            if (compacte)
            {
                RectTransform parentRect = binderRect.parent as RectTransform;
                float largeurParent = parentRect != null ? parentRect.rect.width : Screen.width;
                float hauteurParent = parentRect != null ? parentRect.rect.height : Screen.height;
                binderRect.anchorMin = new Vector2(0.5f, 0.5f);
                binderRect.anchorMax = new Vector2(0.5f, 0.5f);
                binderRect.pivot = new Vector2(0.5f, 0.5f);
                binderRect.anchoredPosition = new Vector2(
                    (positionHorizontaleSelection - 0.5f) * largeurParent,
                    (positionVerticaleSelection - 0.5f) * hauteurParent);
                binderRect.localScale = echelleInitiale * echelleSelectionCompacte;
            }
            else
            {
                binderRect.anchorMin = ancreMinInitiale;
                binderRect.anchorMax = ancreMaxInitiale;
                binderRect.pivot = pivotInitial;
                if (modeSelection && centrerEnModeSelection)
                    binderRect.anchoredPosition = positionSelection;
                else if (!modeSelection && definirPositionConsultation)
                    binderRect.anchoredPosition = positionConsultation;
                else if (!modeSelection)
                    binderRect.anchoredPosition = positionInitiale;
            }
        }
        if (fondAssombrissant != null)
            fondAssombrissant.SetActive(modeSelection && !compacte);
        if (!binderPanel.activeSelf && SoundsManager.Instance != null)
            SoundsManager.Instance.PlayBinderOpenSound();
        binderPanel.SetActive(true);
        RafraichirUI();
    }

    public void Fermer()
    {
        // En mode placement, le bouton X replie le carnet mais garde le choix actif.
        if (modeSelection && binderPanel != null && binderPanel.activeSelf)
        {
            Ouvrir(true, surCarteChoisie, true);
            return;
        }
        Fermer(true);
    }

    public void FermerSelectionDefinitivement()
    {
        Fermer(true);
    }

    public void FermerSilencieusement()
    {
        Fermer(false);
    }

    void Fermer(bool jouerSon)
    {
        if (jouerSon && binderPanel != null && binderPanel.activeSelf && SoundsManager.Instance != null)
            SoundsManager.Instance.PlayBinderCloseSound();
        modeSelection = false;
        selectionCompacte = false;
        surCarteChoisie = null;
        if (canvasCarnet != null) canvasCarnet.sortingOrder = 20;
        if (binderRect != null)
        {
            binderRect.anchorMin = ancreMinInitiale;
            binderRect.anchorMax = ancreMaxInitiale;
            binderRect.pivot = pivotInitial;
            binderRect.anchoredPosition = positionInitiale;
            binderRect.localScale = echelleInitiale;
        }
        if (groupeCanvas != null) groupeCanvas.blocksRaycasts = true;
        if (fondAssombrissant != null) fondAssombrissant.SetActive(true);
        if (binderPanel != null) binderPanel.SetActive(false);
        if (inspectionPanel != null)
        {
            inspectionPanel.SetActive(false);
            DefinirDescriptionCarteOuverte(false);
        }
    }

    public bool CommencerGlisserCarte(int index, PointerEventData eventData)
    {
        if (!modeSelection || index < 0 || index >= toutesLesCartes.Length) return false;
        CarteEmotion carte = toutesLesCartes[index];
        if (carte == null || classeurData == null || !classeurData.Possede(carte)) return false;
        if (canvasCarnet == null) canvasCarnet = GetComponent<Canvas>();

        carteGlissee = carte;
        depotAccepte = false;
        if (groupeCanvas != null) groupeCanvas.blocksRaycasts = false;
        return true;
    }

    public bool EstCarteGlissee(CarteEmotionDragHandler handler)
    {
        return handler != null && carteGlissee != null
            && handler.CarteIndex >= 0
            && handler.CarteIndex < toutesLesCartes.Length
            && toutesLesCartes[handler.CarteIndex] == carteGlissee;
    }

    public void GlisserCarte(int index, PointerEventData eventData)
    {
        if (carteGlissee == null || index < 0 || index >= slotImages.Length) return;
        RectTransform carteRect = slotImages[index].rectTransform;
        RectTransform canvasRect = canvasCarnet != null
            ? canvasCarnet.transform as RectTransform
            : null;
        if (canvasRect == null) return;

        Vector2 positionLocale;
        Camera cameraEvenement = canvasCarnet.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : eventData.pressEventCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, eventData.position, cameraEvenement, out positionLocale))
            carteRect.anchoredPosition = positionLocale;
    }

    public void AccepterDepotCarte()
    {
        if (modeSelection && carteGlissee != null) depotAccepte = true;
    }

    public void TerminerGlisserCarte(int index)
    {
        if (groupeCanvas != null) groupeCanvas.blocksRaycasts = true;
        if (index >= 0 && index < slotImages.Length && slotImages[index] != null)
        {
            Transform parent = slotImages[index].transform.parent;
            if (parent != null) LayoutRebuilder.MarkLayoutForRebuild(parent as RectTransform);
        }

        CarteEmotion carte = carteGlissee;
        bool valide = depotAccepte;
        carteGlissee = null;
        depotAccepte = false;

        if (!valide || carte == null) return;
        System.Action<CarteEmotion> callback = surCarteChoisie;
        FermerSelectionDefinitivement();
        if (callback != null) callback(carte);
    }

    Transform ChercherEnfant(Transform parent, string nom)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform enfant = parent.GetChild(i);
            if (enfant.name == nom) return enfant;
            Transform trouve = ChercherEnfant(enfant, nom);
            if (trouve != null) return trouve;
        }
        return null;
    }

    public void RafraichirUI()
    {
        for (int i = 0; i < slotImages.Length; i++)
        {
            if (slotImages[i] == null) continue;

            Button btn = slotImages[i].GetComponent<Button>();
            CardHoverEffect hoverEffect = slotImages[i].GetComponent<CardHoverEffect>();
            if (hoverEffect == null)
                hoverEffect = slotImages[i].gameObject.AddComponent<CardHoverEffect>();

            CarteEmotionDragHandler dragHandler =
                slotImages[i].GetComponent<CarteEmotionDragHandler>();
            if (dragHandler == null)
                dragHandler = slotImages[i].gameObject.AddComponent<CarteEmotionDragHandler>();
            dragHandler.Configurer(this, i);

            if (i < toutesLesCartes.Length && toutesLesCartes[i] != null)
            {
                CarteEmotion carte = toutesLesCartes[i];
                bool possede = (classeurData != null) && classeurData.Possede(carte);

                if (possede)
                {
                    // CARTE DÉBLOQUÉE
                    slotImages[i].sprite = carte.illustration;
                    slotImages[i].color = Color.white;

                    if (btn != null) btn.enabled = true;
                    if (hoverEffect != null) hoverEffect.isUnlocked = true;
                }
                else
                {
                    // CARTE VERROUILLÉE
                    slotImages[i].sprite = carte.lockedSprite;
                    slotImages[i].color = Color.white;

                    if (btn != null) btn.enabled = false;
                    if (hoverEffect != null) hoverEffect.isUnlocked = false;
                }
            }
            else
            {
                // SLOT VIDE
                slotImages[i].color = emptySlotColor;
                if (btn != null) btn.enabled = false;
                if (hoverEffect != null) hoverEffect.isUnlocked = false;
            }
        }
    }

    private void OnCardClicked(int index)
    {
        if (index >= 0 && index < toutesLesCartes.Length)
        {
            CarteEmotion carte = toutesLesCartes[index];

            if (classeurData != null && classeurData.Possede(carte))
            {
                if (inspectionPanel != null && enlargedCardImage != null)
                {
                    enlargedCardImage.sprite = carte.illustrationExplicative != null
                        ? carte.illustrationExplicative
                        : carte.illustration;

                    Canvas canvasInspection = inspectionPanel.GetComponent<Canvas>();
                    if (canvasInspection == null)
                        canvasInspection = inspectionPanel.AddComponent<Canvas>();
                    canvasInspection.overrideSorting = true;
                    canvasInspection.sortingOrder = OrdreCanvasInspection;
                    if (inspectionPanel.GetComponent<GraphicRaycaster>() == null)
                        inspectionPanel.AddComponent<GraphicRaycaster>();

                    DefinirDescriptionCarteOuverte(true);
                    inspectionPanel.SetActive(true);
                }
            }
        }
    }
    // Ferme uniquement la vue agrandie (zoom) sans fermer le classeur
    public void FermerInspection()
    {
        if (inspectionPanel != null)
        {
            inspectionPanel.SetActive(false);
            DefinirDescriptionCarteOuverte(false);
        }
    }

    void DefinirDescriptionCarteOuverte(bool ouverte)
    {
        CarteReponseUI interfaceCarte = FindAnyObjectByType<CarteReponseUI>();
        if (interfaceCarte != null)
            interfaceCarte.DefinirDescriptionCarteOuverte(ouverte);
    }
}
