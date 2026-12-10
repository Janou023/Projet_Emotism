using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Affiche un champ [NomScene] comme une liste déroulante des scènes du build
/// (File > Build Profiles), pour éviter les fautes de frappe dans les noms de scène.
/// </summary>
[CustomPropertyDrawer(typeof(NomSceneAttribute))]
public class NomSceneDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.String)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }

        List<string> noms = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (!string.IsNullOrEmpty(scene.path))
                noms.Add(Path.GetFileNameWithoutExtension(scene.path));

        string valeur = property.stringValue;
        int index = noms.IndexOf(valeur);
        List<string> options = new List<string>(noms);
        if (index < 0)
        {
            // Valeur vide ou scène absente du build : on la garde visible en tête de liste
            options.Insert(0, string.IsNullOrEmpty(valeur) ? "(choisir une scène)" : valeur + " (absente du build)");
            index = 0;
        }

        EditorGUI.BeginProperty(position, label, property);
        int choix = EditorGUI.Popup(position, label.text, index, options.ToArray());
        if (choix != index)
        {
            int decalage = options.Count - noms.Count;   // 1 si une ligne a été ajoutée en tête
            if (choix >= decalage) property.stringValue = noms[choix - decalage];
        }
        EditorGUI.EndProperty();
    }
}
