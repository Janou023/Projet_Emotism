using UnityEngine;

public class DialoguePrefabLauncher : MonoBehaviour
{
    public DialogueUIBootstrap dialoguePrefab;
    public bool demarrerAuLancement = true;

    // Un seul lanceur par scène : un 2e lanceur (sans réglages) lancerait le JSON par défaut du prefab
    // dès que le premier attend (ex. tutoriel ouvert).
    static DialoguePrefabLauncher lanceurActif;

    DialogueUIBootstrap instance;
    DialogueLaunchSettings launchSettings;
    bool hasLaunchSettings;

    void Awake()
    {
        if (lanceurActif != null && lanceurActif != this)
        {
            Debug.LogWarning("DialoguePrefabLauncher : un autre lanceur est déjà actif (" + lanceurActif.name
                             + "), celui de « " + name + " » est ignoré. Supprime le doublon de la scène.", this);
            enabled = false;
            return;
        }
        lanceurActif = this;

        hasLaunchSettings = DialogueLaunchContext.Consommer(out launchSettings);
        if (dialoguePrefab == null)
        {
            Debug.LogError("DialoguePrefabLauncher : aucun prefab de dialogue n'est assigné.");
            return;
        }

        instance = Instantiate(dialoguePrefab);
    }

    void OnDestroy()
    {
        if (lanceurActif == this) lanceurActif = null;
    }

    void Start()
    {
        if (!demarrerAuLancement || instance == null) return;

        // Entrée dans un pôle émotion : tutoriel du pôle d'abord (une seule fois), puis le dialogue.
        // Le fond du dialogue est posé avant, pour qu'il soit visible derrière le pop-up.
        if (hasLaunchSettings && launchSettings.EstPoleEmotion && !launchSettings.EstDefi)
        {
            instance.AppliquerFond(launchSettings.Fond);
            if (GestionnaireTutoriels.Instance.AfficherTutorielPoleEmotion(LancerDialogue))
                return;
        }
        LancerDialogue();
    }

    void LancerDialogue()
    {
        if (instance == null) return;
        if (hasLaunchSettings)
            instance.LancerDialogue(launchSettings.Json, launchSettings.Fond,
                launchSettings.EstDefi, launchSettings.SceneRetour,
                launchSettings.EcranReussiteSimple, launchSettings.IdDefi);
        else
            instance.LancerDialogue();
    }
}
