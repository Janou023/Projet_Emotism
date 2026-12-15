using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Inspector du SoundsManager : on choisit une scène dans la liste, et on règle les musiques
/// de CETTE scène (chaque scène a les siennes). Le symbole ♪ indique les scènes qui ont déjà une musique.
/// </summary>
[CustomEditor(typeof(SoundsManager))]
public class SoundsManagerEditor : Editor
{
    SerializedProperty musiquesParScene, dureeFonduMusique;
    static string sceneSelectionnee;

    void OnEnable()
    {
        musiquesParScene = serializedObject.FindProperty("musiquesParScene");
        dureeFonduMusique = serializedObject.FindProperty("dureeFonduMusique");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "musiquesParScene", "dureeFonduMusique");

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Musiques par scène", EditorStyles.boldLabel);

        List<string> scenes = ListerScenes();
        if (scenes.Count == 0)
        {
            EditorGUILayout.HelpBox("Aucune scène dans le build (File > Build Profiles).", MessageType.Warning);
            serializedObject.ApplyModifiedProperties();
            return;
        }

        // Scène affichée par défaut : celle où se trouve ce SoundsManager
        if (string.IsNullOrEmpty(sceneSelectionnee) || !scenes.Contains(sceneSelectionnee))
        {
            string sceneObjet = ((Component)target).gameObject.scene.name;
            sceneSelectionnee = scenes.Contains(sceneObjet) ? sceneObjet : scenes[0];
        }

        string[] libelles = new string[scenes.Count];
        for (int i = 0; i < scenes.Count; i++)
        {
            int n = NombreMusiques(scenes[i]);
            libelles[i] = n > 0 ? scenes[i] + "   ♪ " + n : scenes[i];
        }
        int choix = EditorGUILayout.Popup(new GUIContent("Scène à régler", "Choisis une scène pour voir et modifier SES musiques."),
            scenes.IndexOf(sceneSelectionnee), libelles);
        sceneSelectionnee = scenes[Mathf.Clamp(choix, 0, scenes.Count - 1)];

        int index = IndexEntree(sceneSelectionnee);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        if (index < 0)
        {
            EditorGUILayout.LabelField("Pas de musique dans « " + sceneSelectionnee + " ».", EditorStyles.miniLabel);
            if (GUILayout.Button("+ Ajouter des musiques pour « " + sceneSelectionnee + " »", GUILayout.Height(24)))
                AjouterEntree(sceneSelectionnee);
        }
        else
        {
            SerializedProperty entree = musiquesParScene.GetArrayElementAtIndex(index);
            SerializedProperty ancienClip = entree.FindPropertyRelative("clip");
            if (ancienClip.objectReferenceValue != null)
                EditorGUILayout.PropertyField(ancienClip, new GUIContent("Musique (ancien format)"));
            EditorGUILayout.PropertyField(entree.FindPropertyRelative("musiques"),
                new GUIContent("Musiques", "Jouées l'une après l'autre, en boucle."), true);
            EditorGUILayout.PropertyField(entree.FindPropertyRelative("aleatoire"),
                new GUIContent("Aléatoire", "Ordre au hasard, jamais deux fois de suite la même."));
            EditorGUILayout.PropertyField(entree.FindPropertyRelative("volume"), new GUIContent("Volume"));

            EditorGUILayout.Space(2);
            if (GUILayout.Button("Retirer les musiques de « " + sceneSelectionnee + " »", EditorStyles.miniButton))
                musiquesParScene.DeleteArrayElementAtIndex(index);
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.PropertyField(dureeFonduMusique, new GUIContent("Durée du fondu (s)",
            "Fondu quand la musique change d'une scène à l'autre."));
        EditorGUILayout.HelpBox("Une scène sans musique ici est jouée en silence. Si deux scènes ont la même musique, "
                                + "elle continue sans coupure en passant de l'une à l'autre.", MessageType.None);

        serializedObject.ApplyModifiedProperties();
    }

    /// <summary>Scènes du build, plus celles déjà réglées ici mais absentes du build.</summary>
    List<string> ListerScenes()
    {
        List<string> noms = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (!string.IsNullOrEmpty(scene.path))
                noms.Add(Path.GetFileNameWithoutExtension(scene.path));
        for (int i = 0; i < musiquesParScene.arraySize; i++)
        {
            string nom = musiquesParScene.GetArrayElementAtIndex(i).FindPropertyRelative("nomScene").stringValue;
            if (!string.IsNullOrEmpty(nom) && !noms.Contains(nom)) noms.Add(nom);
        }
        return noms;
    }

    int IndexEntree(string scene)
    {
        for (int i = 0; i < musiquesParScene.arraySize; i++)
            if (musiquesParScene.GetArrayElementAtIndex(i).FindPropertyRelative("nomScene").stringValue == scene)
                return i;
        return -1;
    }

    int NombreMusiques(string scene)
    {
        int index = IndexEntree(scene);
        if (index < 0) return 0;
        SerializedProperty entree = musiquesParScene.GetArrayElementAtIndex(index);
        SerializedProperty liste = entree.FindPropertyRelative("musiques");
        int n = entree.FindPropertyRelative("clip").objectReferenceValue != null ? 1 : 0;
        for (int i = 0; i < liste.arraySize; i++)
            if (liste.GetArrayElementAtIndex(i).objectReferenceValue != null) n++;
        return n;
    }

    void AjouterEntree(string scene)
    {
        int i = musiquesParScene.arraySize;
        musiquesParScene.arraySize++;
        // Le nouvel élément copie le précédent : on le remet à zéro
        SerializedProperty entree = musiquesParScene.GetArrayElementAtIndex(i);
        entree.FindPropertyRelative("nomScene").stringValue = scene;
        entree.FindPropertyRelative("musiques").arraySize = 0;
        entree.FindPropertyRelative("aleatoire").boolValue = false;
        entree.FindPropertyRelative("volume").floatValue = 1f;
        entree.FindPropertyRelative("clip").objectReferenceValue = null;
    }
}
