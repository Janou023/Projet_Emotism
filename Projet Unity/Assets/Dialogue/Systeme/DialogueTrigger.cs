using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// À mettre sur un PNJ / objet avec un Collider2D coché "Is Trigger".
/// Le joueur s'approche et appuie sur la touche d'interaction pour lancer le dialogue.
/// </summary>
public class DialogueTrigger : MonoBehaviour
{
    [Header("Source des Données")]
    public DefiController defi;
    public TextAsset jsonDialogue;            // Glisse 'dialogues_tram.json' ici (sinon celui du DefiController)
    public TextAsset jsonDialogueApresEmotion;
    public string sceneApresEmotionDebloquee;
    public bool ouvrirSceneDialogue;
    public string sceneDialogue = "Dialogue";
    public Sprite fondDialogue;
    public bool estUnDefi;
    public bool afficherEcranReussiteSimple;
    public string idDefi;
    public string sceneRetourDefi;
    public bool definirPositionJoueurAuRetour;
    public Vector3 positionJoueurAuRetour;

    [Header("Paramètres d'Interaction")]
    public KeyCode interactKey = KeyCode.E;
    public Transform joueur;
    public float distanceInteraction = 1.5f;
    public float margeClic = 0.5f;
    public bool startAutomatically = false;   // true : démarre dès que le joueur entre dans la zone
    public bool onlyOnce = false;
    public bool ignorerSiEmotionDebloquee;
    public string emotionDejaDebloquee;
    public GameObject hint;                   // Indicateur d'interaction optionnel

    private bool done;
    private bool lancementEnCours;
    private bool arriveeVerifiee;
    static readonly HashSet<string> completedTriggers = new HashSet<string>();
    static readonly HashSet<string> ignorerProchaineEntree = new HashSet<string>();
    // Déclencheurs ignorés dont on a déjà revu le joueur dans la zone (il doit en sortir pour les réarmer).
    static readonly HashSet<string> joueurVuDansZone = new HashSet<string>();

    void Start()
    {
        if (hint != null) hint.SetActive(false);
        if (joueur == null)
        {
            GameObject joueurObjet = GameObject.FindGameObjectWithTag("Player");
            if (joueurObjet != null) joueur = joueurObjet.transform;
        }
        if (joueur == null)
            Debug.LogError("DialogueTrigger : aucun joueur assigné ni trouvé avec le tag Player.");
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        Debug.Log("[DialogueTrigger] Entrée sur " + name + " | ignoré=" + ignorerProchaineEntree.Contains(CleDeclencheur())
            + " | émotion débloquée=" + EmotionDejaDebloquee() + " | auto=" + startAutomatically, this);
        // Le joueur revient parfois exactement sur le déclencheur après le dialogue.
        // Ignore seulement cette collision de retour pour éviter de relancer en boucle.
        if (ignorerProchaineEntree.Contains(CleDeclencheur())) return;   // levé quand le joueur sort de la zone
        if (hint != null && !startAutomatically && !DialogueDejaTermine()) hint.SetActive(true);
        // Le lancement automatique est fait par Update (VerifierJoueurDansZone), une fois la
        // progression chargée : à l'arrivée dans la scène, l'événement peut précéder son chargement.
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (joueurVuDansZone.Contains(CleDeclencheur()))
        {
            ignorerProchaineEntree.Remove(CleDeclencheur());
            joueurVuDansZone.Remove(CleDeclencheur());
        }
        if (hint != null) hint.SetActive(false);
    }

    // Le joueur peut être replacé directement dans la zone (retour d'un pôle) : l'événement
    // d'entrée est alors manqué, et OnTriggerStay n'arrive pas si son corps est endormi.
    // On vérifie donc la position à chaque image pour les déclencheurs automatiques.
    void VerifierJoueurDansZone()
    {
        if (!startAutomatically || lancementEnCours || joueur == null) return;
        if (ignorerSiEmotionDebloquee && ProgressManager.Instance == null) return;   // progression pas encore chargée
        Collider2D zone = GetComponent<Collider2D>();
        if (zone == null || !zone.enabled) return;
        string cle = CleDeclencheur();
        bool dedans = zone.OverlapPoint(joueur.position);
        if (!arriveeVerifiee)
        {
            // Joueur déjà dans la zone à l'arrivée dans la scène (retour d'un pôle ou d'un dialogue) :
            // le dialogue ne se lance pas tout de suite, il faut sortir de la zone puis y rentrer.
            arriveeVerifiee = true;
            if (dedans)
            {
                ignorerProchaineEntree.Add(cle);
                joueurVuDansZone.Add(cle);
            }
        }
        if (ignorerProchaineEntree.Contains(cle))
        {
            // Au retour d'un dialogue, le joueur apparaît d'abord hors de la zone puis est replacé
            // dedans : on ne réarme qu'après l'avoir vu dedans puis dehors (ou après 2 s sans retour).
            if (dedans) joueurVuDansZone.Add(cle);
            else if (joueurVuDansZone.Contains(cle) || Time.timeSinceLevelLoad > 2f)
            {
                ignorerProchaineEntree.Remove(cle);
                joueurVuDansZone.Remove(cle);
            }
            return;
        }
        if (dedans) Launch();
    }

    void Update()
    {
        VerifierJoueurDansZone();
        bool joueurAssezProche = joueur != null &&
            Vector2.SqrMagnitude(transform.position - joueur.position) <= distanceInteraction * distanceInteraction;
        bool toucheInteraction = false;
#if ENABLE_LEGACY_INPUT_MANAGER
        toucheInteraction = Input.GetKeyDown(interactKey) ||
            Input.GetKeyDown(KeyCode.Alpha1) ||
            Input.GetKeyDown(KeyCode.Keypad1);
#endif
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (interactKey == KeyCode.E)
                toucheInteraction |= Keyboard.current.eKey.wasPressedThisFrame;
            else if (interactKey == KeyCode.A)
                toucheInteraction |= Keyboard.current.aKey.wasPressedThisFrame;
            toucheInteraction |= Keyboard.current.digit1Key.wasPressedThisFrame ||
                Keyboard.current.numpad1Key.wasPressedThisFrame;
        }
#endif
        if (joueurAssezProche && toucheInteraction) Launch();

        bool clicGauche = false;
        Vector2 positionEcran = Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
        clicGauche = Input.GetMouseButtonDown(0);
        positionEcran = Input.mousePosition;
#endif
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            clicGauche |= Mouse.current.leftButton.wasPressedThisFrame;
            positionEcran = Mouse.current.position.ReadValue();
        }
#endif
        if (!clicGauche) return;

        Camera cameraPrincipale = Camera.main;
        Collider2D zoneInteraction = GetComponent<Collider2D>();
        if (cameraPrincipale == null || zoneInteraction == null) return;

        Vector2 positionSouris = cameraPrincipale.ScreenToWorldPoint(positionEcran);
        Vector2 pointProche = zoneInteraction.ClosestPoint(positionSouris);
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        Bounds limitesSprite = sprite != null ? sprite.bounds : zoneInteraction.bounds;
        Vector3 pointDansLimites = new Vector3(
            positionSouris.x, positionSouris.y, limitesSprite.center.z);
        if (limitesSprite.Contains(pointDansLimites) ||
            zoneInteraction.OverlapPoint(positionSouris) ||
            Vector2.Distance(positionSouris, pointProche) <= margeClic)
            Launch();
    }

    void Launch()
    {
        if (PauseMenu.EstEnPause) { Debug.Log("[DialogueTrigger] " + name + " : bloqué (pause)", this); return; }
        if (lancementEnCours) { Debug.Log("[DialogueTrigger] " + name + " : bloqué (lancement en cours)", this); return; }
        // Un DialogueManager détruit lors d'un changement de scène ne doit pas
        // laisser son ancien état statique bloquer les interactions suivantes.
        if (DialogueManager.IsActive && DialogueManager.Instance != null) { Debug.Log("[DialogueTrigger] " + name + " : bloqué (dialogue actif)", this); return; }
        if (EmotionDejaDebloquee() && !string.IsNullOrWhiteSpace(sceneApresEmotionDebloquee))
        {
            // Si un déclencheur configuré avec une scène d'entrée possède aussi un
            // dialogue alternatif, jouer ce dialogue sans ouvrir cette scène.
            if (ouvrirSceneDialogue && jsonDialogueApresEmotion != null)
            {
                if (!Application.CanStreamedLevelBeLoaded(sceneDialogue))
                {
                    Debug.LogError("DialogueTrigger : scène de dialogue absente des scènes de build.");
                    return;
                }

                string sceneRetour = gameObject.scene.name;
                if (PauseMenu.Instance != null)
                    PauseMenu.Instance.DefinirSceneOrigineDialogue(sceneRetour);
                if (joueur == null)
                {
                    GameObject joueurObjet = GameObject.FindGameObjectWithTag("Player");
                    if (joueurObjet != null) joueur = joueurObjet.transform;
                }
                if(definirPositionJoueurAuRetour)
                    LoadDefi.DefinirPositionRetour(sceneRetour, positionJoueurAuRetour);
                else if (joueur != null)
                    LoadDefi.DefinirPositionRetour(sceneRetour, joueur.position);
                if (!definirPositionJoueurAuRetour)
                    ignorerProchaineEntree.Add(CleDeclencheur());
                DialogueLaunchContext.Preparer(jsonDialogueApresEmotion, fondDialogue, estUnDefi,
                    sceneRetour, afficherEcranReussiteSimple, idDefi, !estUnDefi);
                done = true;
                lancementEnCours = true;
                if (hint != null) hint.SetActive(false);
                ChargerScene(sceneDialogue);
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneApresEmotionDebloquee))
            {
                Debug.LogError("DialogueTrigger : scène d'entrée absente des scènes de build : " + sceneApresEmotionDebloquee);
                return;
            }

            if (PauseMenu.Instance != null)
                PauseMenu.Instance.ConfigurerPositionRetourDialogue(sceneApresEmotionDebloquee, "Monde");
            done = true;
            if (hint != null) hint.SetActive(false);
            ChargerScene(sceneApresEmotionDebloquee);
            return;
        }
        if (DialogueDejaTermine())
        {
            done = true;
            if (hint != null) hint.SetActive(false);
            return;
        }
        string triggerKey = CleDeclencheur();
        if (onlyOnce && (done || completedTriggers.Contains(triggerKey))) return;

        if (ouvrirSceneDialogue)
        {
            bool utiliserDialogueApresEmotion = EmotionDejaDebloquee()
                && jsonDialogueApresEmotion != null;
            TextAsset jsonDialogueLancement = utiliserDialogueApresEmotion
                ? jsonDialogueApresEmotion
                : jsonDialogue;
            if (jsonDialogueLancement == null && defi == null) defi = FindAnyObjectByType<DefiController>();
            if (jsonDialogueLancement == null && defi != null) jsonDialogueLancement = defi.dialoguesJson;
            if (jsonDialogueLancement == null)
            {
                Debug.LogError("DialogueTrigger : aucun fichier JSON n'est assigné pour ouvrir la scène Dialogue.");
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(sceneDialogue))
            {
                Debug.LogError("DialogueTrigger : scène de dialogue absente des scènes de build : " + sceneDialogue);
                return;
            }

            string sceneRetour = utiliserDialogueApresEmotion
                ? gameObject.scene.name
                : string.IsNullOrEmpty(sceneRetourDefi) ? gameObject.scene.name : sceneRetourDefi;
            bool positionRetourConfiguree = false;
            if (PauseMenu.Instance != null)
            {
                PauseMenu.Instance.DefinirSceneOrigineDialogue(gameObject.scene.name);
                if (!utiliserDialogueApresEmotion)
                    positionRetourConfiguree = PauseMenu.Instance.ConfigurerPositionRetourDialogue(
                        gameObject.scene.name, sceneRetour);
            }
            if (definirPositionJoueurAuRetour)
                LoadDefi.DefinirPositionRetour(sceneRetour, positionJoueurAuRetour);
            else if (!positionRetourConfiguree && sceneRetour == gameObject.scene.name && joueur != null)
                LoadDefi.DefinirPositionRetour(sceneRetour, joueur.position);
            if (startAutomatically && utiliserDialogueApresEmotion
                && !definirPositionJoueurAuRetour
                && string.Equals(sceneRetour, gameObject.scene.name, System.StringComparison.OrdinalIgnoreCase))
                ignorerProchaineEntree.Add(triggerKey);
            DialogueLaunchContext.Preparer(jsonDialogueLancement, fondDialogue, estUnDefi,
                sceneRetour, afficherEcranReussiteSimple, idDefi, !estUnDefi);
            done = true;
            lancementEnCours = true;
            if (onlyOnce) completedTriggers.Add(triggerKey);
            if (hint != null) hint.SetActive(false);
            ChargerScene(sceneDialogue);
            return;
        }

        if (defi == null) defi = FindAnyObjectByType<DefiController>();
        if (defi == null)
        {
            Debug.LogError("DialogueTrigger : aucun DefiController trouvé dans la scène.");
            return;
        }

        done = true;
        if (onlyOnce) completedTriggers.Add(triggerKey);
        if (hint != null) hint.SetActive(false);

        TextAsset json = jsonDialogue != null ? jsonDialogue : defi.dialoguesJson;
        defi.Lancer(json, 0);
    }

    /// <summary>
    /// Vrai quand le joueur est assez près pour lancer le dialogue avec E ou un clic
    /// (utilisé par IndicationInteraction pour afficher l'aide).
    /// </summary>
    public bool PeutInteragir()
    {
        if (startAutomatically || lancementEnCours || joueur == null || !isActiveAndEnabled) return false;
        if (PauseMenu.EstEnPause) return false;
        if (DialogueManager.IsActive && DialogueManager.Instance != null) return false;
        if (DialogueDejaTermine()) return false;
        if (onlyOnce && (done || completedTriggers.Contains(CleDeclencheur()))) return false;
        return Vector2.SqrMagnitude(transform.position - joueur.position) <= distanceInteraction * distanceInteraction;
    }

    // Si la transition en fondu est refusée (déjà en cours), on charge directement la scène
    // pour ne pas rester bloqué avec « lancement en cours ».
    void ChargerScene(string scene)
    {
        if (FadeManager.Instance != null && FadeManager.Instance.LoadSceneWithFade(scene)) return;
        SceneManager.LoadScene(scene);
    }

    bool DialogueDejaTermine()
    {
        return EmotionDejaDebloquee() && jsonDialogueApresEmotion == null
            && string.IsNullOrWhiteSpace(sceneApresEmotionDebloquee);
    }

    bool EmotionDejaDebloquee()
    {
        return ignorerSiEmotionDebloquee
            && !string.IsNullOrWhiteSpace(emotionDejaDebloquee)
            && ProgressManager.Instance != null
            && ProgressManager.Instance.IsEmotionUnlocked(emotionDejaDebloquee);
    }

    string CleDeclencheur()
    {
        string chemin = transform.name;
        Transform parent = transform.parent;
        while (parent != null)
        {
            chemin = parent.name + "/" + chemin;
            parent = parent.parent;
        }
        return gameObject.scene.path + "/" + chemin;
    }
}
