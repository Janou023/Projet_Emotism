using UnityEngine;

public class DialoguePrefabLauncher : MonoBehaviour
{
    public DialogueUIBootstrap dialoguePrefab;
    public bool demarrerAuLancement = true;

    DialogueUIBootstrap instance;
    DialogueLaunchSettings launchSettings;
    bool hasLaunchSettings;

    void Awake()
    {
        hasLaunchSettings = DialogueLaunchContext.Consommer(out launchSettings);
        if (dialoguePrefab == null)
        {
            Debug.LogError("DialoguePrefabLauncher : aucun prefab de dialogue n'est assigné.");
            return;
        }

        instance = Instantiate(dialoguePrefab);
    }

    void Start()
    {
        if (!demarrerAuLancement || instance == null) return;

        // Entrée dans un pôle émotion : tutoriel du pôle d'abord (une seule fois), puis le dialogue
        if (hasLaunchSettings && launchSettings.EstPoleEmotion && !launchSettings.EstDefi
            && GestionnaireTutoriels.Instance.AfficherTutorielPoleEmotion(LancerDialogue))
            return;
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
