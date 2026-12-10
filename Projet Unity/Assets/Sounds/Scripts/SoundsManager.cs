using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Audio;

/// <summary>Sur un champ texte : l'Inspector propose la liste des scènes du build (voir Editor/NomSceneDrawer).</summary>
public class NomSceneAttribute : PropertyAttribute { }

[System.Serializable]
public class MusiqueParScene
{
   [NomScene] public string nomScene;
   [Tooltip("Une ou plusieurs musiques : jouées l'une après l'autre, en boucle.")]
   public List<AudioClip> musiques = new List<AudioClip>();
   [Tooltip("Coché : ordre aléatoire (jamais deux fois de suite la même). Décoché : dans l'ordre de la liste.")]
   public bool aleatoire;
   [Range(0f, 1f)] public float volume = 1f;

   // Ancien format (une seule musique) : repris dans « musiques » (voir SoundsManager.OnValidate)
   [HideInInspector] public AudioClip clip;

   /// <summary>Musiques à jouer (sans les cases vides).</summary>
   public List<AudioClip> Pistes()
   {
      List<AudioClip> pistes = new List<AudioClip>();
      if (clip != null) pistes.Add(clip);
      if (musiques != null)
         foreach (AudioClip m in musiques)
            if (m != null && !pistes.Contains(m)) pistes.Add(m);
      return pistes;
   }
}

public class SoundsManager : MonoBehaviour
{
   public static SoundsManager Instance { get; private set; }

   [SerializeField] private AudioSource SoundFxObject;
   [Header("Groupes du mixer")]
   [SerializeField] private AudioMixerGroup groupeMusique;
   [SerializeField] private AudioMixerGroup groupeAmbiance;
   [SerializeField] private AudioMixerGroup groupeSfx;
   [Header("Musiques par scène")]
   [Tooltip("Une ligne par scène. La musique continue sans coupure si la scène suivante utilise la même.")]
   [SerializeField] private MusiqueParScene[] musiquesParScene = new MusiqueParScene[0];
   [Tooltip("Durée du fondu quand la musique change d'une scène à l'autre (secondes).")]
   [SerializeField, Min(0f)] private float dureeFonduMusique = 1f;
   [SerializeField] private string sceneParametres = "MenuParametres";
   [SerializeField] private AudioClip clipAmbiance;
   [SerializeField] private string sceneAmbiance = "Monde";
   [SerializeField, Range(0f, 1f)] private float volumeAmbiance = 1f;
   [SerializeField] private AudioClip clipClavier;
   [SerializeField, Range(0f, 1f)] private float volumeClavier = 0.25f;
   [SerializeField] private AudioClip clipEntreePolePeur;
   [SerializeField, Range(0f, 1f)] private float volumeEntreePolePeur = 1f;
   [SerializeField] private string scenePolePeur = "PolePeur";
   [Header("Sons d'interface")]
   [SerializeField] private AudioClip sonCarteDeposee;
   [SerializeField, Range(0f, 1f)] private float volumeCarteDeposee = 1f;
   [SerializeField] private AudioClip sonClasseurOuvert;
   [SerializeField, Range(0f, 1f)] private float volumeClasseurOuvert = 1f;
   [SerializeField] private AudioClip sonClasseurFerme;
   [SerializeField, Range(0f, 1f)] private float volumeClasseurFerme = 1f;
   [SerializeField] private AudioClip sonCarteCorrecte;
   [SerializeField, Range(0f, 1f)] private float volumeCarteCorrecte = 1f;
   [SerializeField] private AudioClip sonCarteIncorrecte;
   [SerializeField, Range(0f, 1f)] private float volumeCarteIncorrecte = 1f;
   [SerializeField] private AudioClip sonDefiReussi;
   [SerializeField, Range(0f, 1f)] private float volumeDefiReussi = 1f;
   [SerializeField] private AudioClip sonSurvolBouton;
   [SerializeField, Range(0f, 1f)] private float volumeSurvolBouton = 1f;
   [SerializeField] private AudioClip sonClicBouton;
   [SerializeField, Range(0f, 1f)] private float volumeClicBouton = 1f;
   [SerializeField] private AudioClip sonNouvelleCarte;
   [SerializeField, Range(0f, 1f)] private float volumeNouvelleCarte = 1f;
   private AudioSource sourceAmbiance;
   private AudioSource sourceMusique;
   private AudioSource sourceClavier;
   private AudioSource sourceEntreePolePeur;
   private AudioSource sourceClicBouton;
   private AudioSource sourceSurvolBouton;
   private int frameSonClasseur = -1;
   private MusiqueParScene musiqueActuelle;   // réglage de la scène en cours (null = pas de musique)
   private AudioClip pisteActuelle;
   private Coroutine fonduMusique;
   private readonly HashSet<Button> boutonsAvecSons = new HashSet<Button>();

   public bool HasChallengeSuccessSound => sonDefiReussi != null;
   public bool HasNewCardSound => sonNouvelleCarte != null;

   private void Awake()
   {
      if (Instance == null)
      {
         Instance = this;
         DontDestroyOnLoad(gameObject);
         sourceAmbiance = gameObject.AddComponent<AudioSource>();
         sourceAmbiance.playOnAwake = false;
         sourceAmbiance.loop = true;
         sourceAmbiance.spatialBlend = 0f;
         sourceAmbiance.outputAudioMixerGroup = groupeAmbiance;
         sourceMusique = gameObject.AddComponent<AudioSource>();
         sourceMusique.playOnAwake = false;
         sourceMusique.loop = true;
         sourceMusique.spatialBlend = 0f;
         sourceMusique.outputAudioMixerGroup = groupeMusique;
         // Le menu pause coupe le son du jeu (AudioListener.pause) : la musique, elle, continue
         sourceMusique.ignoreListenerPause = true;
         sourceClavier = gameObject.AddComponent<AudioSource>();
         sourceClavier.playOnAwake = false;
         sourceClavier.loop = true;
         sourceClavier.spatialBlend = 0f;
         sourceClavier.outputAudioMixerGroup = groupeSfx;
         sourceEntreePolePeur = gameObject.AddComponent<AudioSource>();
         sourceEntreePolePeur.playOnAwake = false;
         sourceEntreePolePeur.spatialBlend = 0f;
         sourceEntreePolePeur.outputAudioMixerGroup = groupeSfx;
         SceneManager.sceneLoaded += GererAmbianceScene;
         MettreAJourAmbiance(SceneManager.GetActiveScene());
         MettreAJourMusique(SceneManager.GetActiveScene());
         ConfigurerSonsBoutons();
      }
      else
      {
         // Un seul SoundsManager reste pendant tout le jeu (celui de la 1re scène chargée).
         // Celui de cette scène est un doublon : il lui transmet ses musiques avant de disparaître,
         // pour que chaque scène puisse avoir ses propres musiques réglées dans la scène.
         Instance.ReprendreMusiques(musiquesParScene);
         Destroy(gameObject);
      }
   }

   /// <summary>Ajoute (ou remplace, scène par scène) des réglages de musique venant d'un autre SoundsManager.</summary>
   void ReprendreMusiques(MusiqueParScene[] autres)
   {
      if (autres == null || autres.Length == 0) return;
      List<MusiqueParScene> liste = new List<MusiqueParScene>();
      if (musiquesParScene != null) liste.AddRange(musiquesParScene);

      foreach (MusiqueParScene autre in autres)
      {
         if (autre == null || string.IsNullOrEmpty(autre.nomScene) || autre.Pistes().Count == 0) continue;
         int index = liste.FindIndex(m => m != null && m.nomScene == autre.nomScene);
         if (index >= 0) liste[index] = autre;
         else liste.Add(autre);
      }
      musiquesParScene = liste.ToArray();
   }

   private void OnDestroy()
   {
      if (Instance == this)
      {
         SceneManager.sceneLoaded -= GererAmbianceScene;
         Instance = null;
      }
   }

   private void GererAmbianceScene(Scene scene, LoadSceneMode mode)
   {
      MettreAJourAmbiance(scene);
      MettreAJourMusique(scene);
      ConfigurerSonsBoutons();

      if (scene.name == scenePolePeur)
      {
         if (clipEntreePolePeur == null)
         {
            Debug.LogWarning("SoundsManager : assigne un clip au champ Clip Entree Pole Peur.", this);
            return;
         }

         sourceEntreePolePeur.Stop();
         sourceEntreePolePeur.volume = volumeEntreePolePeur;
         sourceEntreePolePeur.PlayOneShot(clipEntreePolePeur);
      }
   }

   private void MettreAJourAmbiance(Scene scene)
   {
      if (sourceAmbiance == null || clipAmbiance == null) return;

      if (scene.name == sceneAmbiance)
      {
         sourceAmbiance.clip = clipAmbiance;
         sourceAmbiance.volume = volumeAmbiance;
         if (!sourceAmbiance.isPlaying)
            sourceAmbiance.Play();
      }
      else
      {
         sourceAmbiance.Stop();
      }
   }

   // ---------------- musique

   private void MettreAJourMusique(Scene scene)
   {
      if (sourceMusique == null) return;
      if (scene.name == sceneParametres) return;   // le menu des paramètres garde la musique en cours

      MusiqueParScene musique = TrouverMusique(scene.name);
      List<AudioClip> pistes = musique != null ? musique.Pistes() : new List<AudioClip>();
      if (pistes.Count == 0)
      {
         musiqueActuelle = null;
         ChangerPiste(null, 0f);
         return;
      }

      musiqueActuelle = musique;

      // La musique en cours fait partie de cette scène : elle continue sans coupure
      if (pisteActuelle != null && pistes.Contains(pisteActuelle))
      {
         sourceMusique.loop = pistes.Count == 1;
         if (fonduMusique == null)
         {
            if (!sourceMusique.isPlaying) sourceMusique.Play();
            sourceMusique.volume = musique.volume;
         }
         return;
      }

      AudioClip premiere = musique.aleatoire ? pistes[Random.Range(0, pistes.Count)] : pistes[0];
      ChangerPiste(premiere, musique.volume);
   }

   MusiqueParScene TrouverMusique(string nomScene)
   {
      if (musiquesParScene == null) return null;
      foreach (MusiqueParScene entree in musiquesParScene)
         if (entree != null && entree.nomScene == nomScene)
            return entree;
      return null;
   }

   /// <summary>Passe à une autre musique avec un fondu (null = couper la musique).</summary>
   void ChangerPiste(AudioClip clip, float volume)
   {
      if (clip != null && clip == pisteActuelle && sourceMusique.isPlaying && fonduMusique == null)
      {
         sourceMusique.volume = volume;
         return;
      }
      if (fonduMusique != null) StopCoroutine(fonduMusique);
      pisteActuelle = clip;
      fonduMusique = StartCoroutine(FonduMusique(clip, volume));
   }

   IEnumerator FonduMusique(AudioClip clip, float volume)
   {
      float demiDuree = dureeFonduMusique * 0.5f;

      // Fondu de sortie de la musique précédente
      if (sourceMusique.isPlaying && sourceMusique.clip != null && demiDuree > 0f)
      {
         float depart = sourceMusique.volume;
         for (float t = 0f; t < demiDuree; t += Time.unscaledDeltaTime)
         {
            sourceMusique.volume = Mathf.Lerp(depart, 0f, t / demiDuree);
            yield return null;
         }
      }
      sourceMusique.Stop();
      sourceMusique.clip = clip;
      if (clip == null)
      {
         fonduMusique = null;
         yield break;
      }

      // Fondu d'entrée de la nouvelle
      sourceMusique.loop = musiqueActuelle == null || musiqueActuelle.Pistes().Count <= 1;
      sourceMusique.volume = demiDuree > 0f ? 0f : volume;
      sourceMusique.Play();
      for (float t = 0f; t < demiDuree; t += Time.unscaledDeltaTime)
      {
         sourceMusique.volume = Mathf.Lerp(0f, volume, t / demiDuree);
         yield return null;
      }
      sourceMusique.volume = volume;
      fonduMusique = null;
   }

   private void Update()
   {
      if (sourceMusique == null || musiqueActuelle == null) return;

      // Réglage relu à chaque image : un changement dans l'Inspector (volume…) s'applique en direct
      MusiqueParScene reglage = TrouverMusique(musiqueActuelle.nomScene);
      if (reglage != null) musiqueActuelle = reglage;
      if (fonduMusique != null) return;   // le fondu gère le volume pendant qu'il tourne
      sourceMusique.volume = musiqueActuelle.volume;

      // Plusieurs musiques dans la scène : quand l'une se termine, on enchaîne la suivante
      if (sourceMusique.loop || sourceMusique.clip == null || sourceMusique.isPlaying) return;
      if (!Application.isFocused) return;   // jeu en arrière-plan : la musique n'est pas finie, elle est suspendue

      List<AudioClip> pistes = musiqueActuelle.Pistes();
      if (pistes.Count == 0) return;
      int index = pistes.IndexOf(sourceMusique.clip);
      int suivante;
      if (musiqueActuelle.aleatoire && pistes.Count > 1)
      {
         suivante = Random.Range(0, pistes.Count - 1);
         if (suivante >= index) suivante++;   // jamais deux fois de suite la même
      }
      else
      {
         suivante = (index + 1) % pistes.Count;
      }

      pisteActuelle = pistes[suivante];
      sourceMusique.clip = pisteActuelle;
      sourceMusique.volume = musiqueActuelle.volume;
      sourceMusique.Play();
   }

#if UNITY_EDITOR
   private void OnValidate()
   {
      // Ancien format (un seul clip par scène) : on le range dans la liste des musiques
      if (musiquesParScene == null) return;
      foreach (MusiqueParScene entree in musiquesParScene)
      {
         if (entree == null || entree.clip == null) continue;
         if (entree.musiques == null) entree.musiques = new List<AudioClip>();
         if (!entree.musiques.Contains(entree.clip)) entree.musiques.Insert(0, entree.clip);
         entree.clip = null;
      }
   }
#endif

   public void StartTypingSound()
   {
      if (clipClavier == null || sourceClavier == null) return;

      sourceClavier.clip = clipClavier;
      sourceClavier.volume = volumeClavier;
      if (!sourceClavier.isPlaying)
         sourceClavier.Play();
   }

   public void StopTypingSound()
   {
      if (sourceClavier != null && sourceClavier.isPlaying)
         sourceClavier.Stop();
   }

   public void PlayCardPlacedSound() => PlayInterfaceSound(sonCarteDeposee, volumeCarteDeposee);
   public void PlayBinderOpenSound() => PlayBinderSound(sonClasseurOuvert, volumeClasseurOuvert);
   public void PlayBinderCloseSound() => PlayBinderSound(sonClasseurFerme, volumeClasseurFerme);
   public bool PlayCorrectCardSound() => PlayInterfaceSound(sonCarteCorrecte, volumeCarteCorrecte) != null;
   public void PlayWrongCardSound() => PlayInterfaceSound(sonCarteIncorrecte, volumeCarteIncorrecte);
   public bool PlayChallengeSuccessSound() => PlayInterfaceSound(sonDefiReussi, volumeDefiReussi) != null;
   public void PlayButtonHoverSound()
   {
      if (sourceSurvolBouton != null && sourceSurvolBouton.isPlaying) return;
      sourceSurvolBouton = PlayInterfaceSound(sonSurvolBouton, volumeSurvolBouton);
   }

   public void PlayButtonClickSound()
   {
      if (Time.frameCount == frameSonClasseur) return;
      if (sourceClicBouton != null && sourceClicBouton.isPlaying) return;
      sourceClicBouton = PlayInterfaceSound(sonClicBouton, volumeClicBouton);
   }
   public bool PlayNewCardSound() => PlayInterfaceSound(sonNouvelleCarte, volumeNouvelleCarte) != null;

   void PlayBinderSound(AudioClip clip, float volume)
   {
      frameSonClasseur = Time.frameCount;
      if (sourceClicBouton != null && sourceClicBouton.isPlaying) return;
      sourceClicBouton = PlayInterfaceSound(clip, volume);
   }

   AudioSource PlayInterfaceSound(AudioClip clip, float volume)
   {
      if (clip == null) return null;

      AudioSource source = new GameObject("SonInterface").AddComponent<AudioSource>();
      source.transform.SetParent(transform, false);
      source.playOnAwake = false;
      source.spatialBlend = 0f;
      source.outputAudioMixerGroup = groupeSfx;
      // Sons d'interface (boutons, carnet…) : joués tout de suite, même dans le menu pause.
      // Sinon ils sont mis en attente et se jouent tous ensemble à la fermeture du menu.
      source.ignoreListenerPause = true;
      source.clip = clip;
      source.volume = volume;
      source.Play();
      Destroy(source.gameObject, clip.length);
      return source;
   }

   void ConfigurerSonsBoutons()
   {
      boutonsAvecSons.RemoveWhere(bouton => bouton == null);
      Button[] boutons = FindObjectsByType<Button>(
         FindObjectsInactive.Include, FindObjectsSortMode.None);

      foreach (Button bouton in boutons)
      {
         if (bouton == null || !boutonsAvecSons.Add(bouton)) continue;

         EventTrigger trigger = bouton.GetComponent<EventTrigger>();
         if (trigger == null) trigger = bouton.gameObject.AddComponent<EventTrigger>();
         if (trigger.triggers == null) trigger.triggers = new List<EventTrigger.Entry>();

         AjouterEvenementBouton(trigger, bouton, EventTriggerType.PointerEnter, true);
         AjouterEvenementBouton(trigger, bouton, EventTriggerType.PointerClick, false);
      }
   }

   void AjouterEvenementBouton(
      EventTrigger trigger, Button bouton, EventTriggerType type, bool survol)
   {
      if (!survol && EstDansZoneTexteDialogue(bouton)) return;

      EventTrigger.Entry entree = new EventTrigger.Entry { eventID = type };
      entree.callback.AddListener(_ =>
      {
         if (bouton == null || !bouton.IsInteractable()) return;
         if (survol) PlayButtonHoverSound();
         else PlayButtonClickSound();
      });
      trigger.triggers.Add(entree);
   }

   static bool EstDansZoneTexteDialogue(Button bouton)
   {
      DialogueManager[] dialogues = FindObjectsByType<DialogueManager>(
         FindObjectsInactive.Include, FindObjectsSortMode.None);
      foreach (DialogueManager dialogue in dialogues)
      {
         if (dialogue.dialoguePanel == null) continue;

         Transform panneau = dialogue.dialoguePanel.transform;
         if (bouton.transform == panneau || bouton.transform.IsChildOf(panneau))
            return true;
      }

      return false;
   }

   public void PlaySound(AudioClip clip, Vector3 position, float volume )
   {
      if (clip == null || SoundFxObject == null) return;

    AudioSource audioSource = Instantiate(SoundFxObject, position, Quaternion.identity);
    audioSource.transform.SetParent(transform, true);
    audioSource.playOnAwake = false;
    audioSource.clip = clip;
    audioSource.volume = volume;
   audioSource.outputAudioMixerGroup = groupeSfx;
    audioSource.Play();

    float clipLength = clip.length;
    Destroy(audioSource.gameObject, clipLength);
  }
}
