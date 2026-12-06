using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FadeManager : MonoBehaviour
{
    public CanvasGroup fadeCanvasGroup;
    public float fadeDuration = 0.5f;
    public static FadeManager Instance;
    private bool transitionEnCours;
    private float debutTransition;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);
        }
        else
        {
            Destroy(transform.root.gameObject);
        }
    }

    void Start()
    {
        StartCoroutine(FadeIn());
    }

    /// <summary>Renvoie false si la transition a été refusée (déjà en cours, scène absente...).</summary>
    public bool LoadSceneWithFade(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName)) return false;
        if (transitionEnCours)
        {
            // Une transition normale dure moins de quelques secondes : au-delà, elle est considérée
            // comme bloquée (coroutine interrompue) et on repart sur une transition propre.
            if (Time.unscaledTime - debutTransition < 6f)
            {
                Debug.LogWarning("FadeManager : transition déjà en cours, " + sceneName + " refusée.");
                return false;
            }
            Debug.LogWarning("FadeManager : transition bloquée détectée, réinitialisation.");
            StopAllCoroutines();
            transitionEnCours = false;
        }
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("FadeManager : scène absente des scènes de build : " + sceneName);
            return false;
        }

        transitionEnCours = true;
        debutTransition = Time.unscaledTime;
        StartCoroutine(LoadSceneCoroutine(sceneName));
        return true;
    }

    private IEnumerator LoadSceneCoroutine(string sceneName)
    {
        yield return FadeOut();
        AsyncOperation chargement = SceneManager.LoadSceneAsync(sceneName);
        if (chargement == null)
        {
            transitionEnCours = false;
            yield break;
        }

        yield return chargement;
        yield return FadeIn();
        transitionEnCours = false;
    }

    public IEnumerator FadeIn()
    {
        if (fadeCanvasGroup == null) yield break;

        fadeCanvasGroup.interactable = false;
        fadeCanvasGroup.blocksRaycasts = true;
        fadeCanvasGroup.alpha = 1;
        float elapsedTime = 0;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            fadeCanvasGroup.alpha = 1 - (elapsedTime / fadeDuration);
            yield return null;
        }
        fadeCanvasGroup.alpha = 0;
        fadeCanvasGroup.blocksRaycasts = false;
        fadeCanvasGroup.interactable = true;
    }

    public IEnumerator FadeOut()
    {
        if (fadeCanvasGroup == null) yield break;

        fadeCanvasGroup.interactable = false;
        fadeCanvasGroup.blocksRaycasts = true;
        fadeCanvasGroup.alpha = 0;
        float elapsedTime = 0;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            fadeCanvasGroup.alpha = elapsedTime / fadeDuration;
            yield return null;
        }
        fadeCanvasGroup.alpha = 1;
    }
}
