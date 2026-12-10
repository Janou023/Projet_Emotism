using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Inspector des tutoriels : pages avec texte + image / GIF / vidéo, réglages de mise en page,
/// et aperçu du pop-up dans un écran de jeu (le coin de la fenêtre se tire pour la redimensionner).
/// </summary>
[CustomEditor(typeof(ContenuTutoriel))]
public class ContenuTutorielEditor : Editor
{
    SerializedProperty id, titre, texte, pages;
    SerializedProperty tailleAutomatique, largeurPourcent, hauteurPourcent;
    SerializedProperty tailleTitre, tailleTexte, alignementHorizontal, alignementVertical, texteBoutonFermer;
    SerializedProperty largeurBoutons, hauteurBoutons, tailleTexteBoutons;

    int pageApercu;
    static int formatEcran;   // 0 = 16:9, 1 = 16:10, 2 = 4:3
    static readonly string[] NomsFormats = { "Écran 16:9", "Écran 16:10", "Écran 4:3" };
    static readonly float[] RatiosFormats = { 16f / 9f, 16f / 10f, 4f / 3f };
    static bool sectionFenetre = true, sectionTexte = true, sectionBoutons = true;

    // Mise en page du vrai panneau (lue dans le prefab Resources/Tutoriels/PanneauTutoriel)
    bool panneauLu;
    Vector2 tailleSansMedia = new Vector2(400f, 270f);
    Vector2 pourcentAvecMedia = new Vector2(85f, 90f);
    TutorielPopUP.Ancrage description = new TutorielPopUP.Ancrage(
        new Vector2(0f, 0.24f), new Vector2(1f, 0.78f), new Vector2(14f, 0f), new Vector2(-14f, 0f));
    Vector2 texteOffsetMin = new Vector2(20f, 16f), texteOffsetMax = Vector2.zero;
    Color couleurTexte = new Color(0.188f, 0.196f, 0.22f);

    static readonly Color CouleurEcran = new Color(0.32f, 0.36f, 0.33f);
    static readonly Color CouleurPanneau = new Color(0.9529412f, 0.9411765f, 0.9098039f);
    static readonly Color CouleurDescription = new Color(1f, 0.9882353f, 0.9607843f);
    static readonly Color CouleurBouton = new Color(0.89411765f, 0.85882354f, 0.78431374f);
    static readonly Color CouleurPoignee = new Color(0.65882355f, 0.3529412f, 0.1882353f);

    void OnEnable()
    {
        id = serializedObject.FindProperty("id");
        titre = serializedObject.FindProperty("titre");
        texte = serializedObject.FindProperty("texte");
        pages = serializedObject.FindProperty("pages");
        tailleAutomatique = serializedObject.FindProperty("tailleAutomatique");
        largeurPourcent = serializedObject.FindProperty("largeurPourcent");
        hauteurPourcent = serializedObject.FindProperty("hauteurPourcent");
        tailleTitre = serializedObject.FindProperty("tailleTitre");
        tailleTexte = serializedObject.FindProperty("tailleTexte");
        alignementHorizontal = serializedObject.FindProperty("alignementHorizontal");
        alignementVertical = serializedObject.FindProperty("alignementVertical");
        texteBoutonFermer = serializedObject.FindProperty("texteBoutonFermer");
        largeurBoutons = serializedObject.FindProperty("largeurBoutons");
        hauteurBoutons = serializedObject.FindProperty("hauteurBoutons");
        tailleTexteBoutons = serializedObject.FindProperty("tailleTexteBoutons");
    }

    public override bool RequiresConstantRepaint()
    {
        ContenuTutoriel c = (ContenuTutoriel)target;
        if (c.pages == null) return false;
        foreach (PageTutoriel p in c.pages)
            if (p != null && p.typeMedia == TypeMedia.Gif && p.imagesGif != null && p.imagesGif.Count > 1) return true;
        return false;
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        LirePanneau();

        EditorGUILayout.PropertyField(id, new GUIContent("Identifiant", "Unique : sert à retenir si le tutoriel a déjà été vu."));
        EditorGUILayout.PropertyField(titre, new GUIContent("Titre"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("dansListeTutoriels"), new GUIContent("Dans la liste du menu pause",
            "Une fois vu, le tutoriel peut être revu depuis « Tutoriels » dans le menu pause."));
        EditorGUILayout.Space(6);

        // ---------------- pages
        if (pages.arraySize == 0)
        {
            EditorGUILayout.PropertyField(texte, new GUIContent("Texte"));
            EditorGUILayout.HelpBox("Pour ajouter une image, un GIF ou une vidéo, ou découper le tutoriel en plusieurs pages, "
                                    + "clique sur « Ajouter une page » (le texte ci-dessus devient la page 1).", MessageType.Info);
        }
        else
        {
            EditorGUILayout.LabelField("Pages", EditorStyles.boldLabel);
            for (int i = 0; i < pages.arraySize; i++)
                if (!DessinerPage(i)) return;   // une page a été déplacée / supprimée
        }
        if (GUILayout.Button("+ Ajouter une page", GUILayout.Height(24)))
            AjouterPage();

        // ---------------- fenêtre
        EditorGUILayout.Space(6);
        sectionFenetre = EditorGUILayout.BeginFoldoutHeaderGroup(sectionFenetre, "Fenêtre");
        if (sectionFenetre)
        {
            EditorGUILayout.PropertyField(tailleAutomatique, new GUIContent("Taille automatique",
                "Taille d'origine du panneau, ou " + pourcentAvecMedia.x + " % × " + pourcentAvecMedia.y
                + " % de l'écran quand une page contient un média."));
            using (new EditorGUI.DisabledScope(tailleAutomatique.boolValue))
            {
                EditorGUILayout.PropertyField(largeurPourcent, new GUIContent("Largeur (% de l'écran)"));
                EditorGUILayout.PropertyField(hauteurPourcent, new GUIContent("Hauteur (% de l'écran)"));
            }
            if (tailleAutomatique.boolValue)
                EditorGUILayout.HelpBox("Décoche « Taille automatique » pour choisir la taille, ou tire le coin de la fenêtre dans l'aperçu.", MessageType.None);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ---------------- texte
        sectionTexte = EditorGUILayout.BeginFoldoutHeaderGroup(sectionTexte, "Texte");
        if (sectionTexte)
        {
            EditorGUILayout.PropertyField(tailleTitre, new GUIContent("Taille du titre"));
            EditorGUILayout.PropertyField(tailleTexte, new GUIContent("Taille du texte", "Taille par défaut des pages (chaque page peut avoir la sienne). "
                + "Taille maximale : en jeu, le texte rétrécit tout seul s'il ne rentre pas."));
            EditorGUILayout.PropertyField(alignementHorizontal, new GUIContent("Alignement"));
            EditorGUILayout.PropertyField(alignementVertical, new GUIContent("Position verticale"));
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ---------------- boutons
        sectionBoutons = EditorGUILayout.BeginFoldoutHeaderGroup(sectionBoutons, "Boutons (bas de la fenêtre)");
        if (sectionBoutons)
        {
            EditorGUILayout.PropertyField(largeurBoutons, new GUIContent("Largeur des boutons"));
            EditorGUILayout.PropertyField(hauteurBoutons, new GUIContent("Hauteur des boutons", "La zone de texte remonte pour leur laisser la place."));
            EditorGUILayout.PropertyField(tailleTexteBoutons, new GUIContent("Taille du texte des boutons"));
            EditorGUILayout.PropertyField(texteBoutonFermer, new GUIContent("Bouton de fin", "Texte du bouton de la dernière page. Vide = « Continuer »."));
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        serializedObject.ApplyModifiedProperties();

        // ---------------- aperçu
        EditorGUILayout.Space(10);
        DessinerApercu();

        EditorGUILayout.Space(4);
        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button(Application.isPlaying ? "Tester dans le jeu" : "Tester dans le jeu (lance le mode Play)", GUILayout.Height(26)))
                GestionnaireTutoriels.Instance.AfficherMessage((ContenuTutoriel)target);
        }
    }

    // ------------------------------------------------------------ pages

    bool DessinerPage(int i)
    {
        SerializedProperty page = pages.GetArrayElementAtIndex(i);
        SerializedProperty texteP = page.FindPropertyRelative("texte");
        SerializedProperty type = page.FindPropertyRelative("typeMedia");

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.BeginHorizontal();
        string resume = "Page " + (i + 1) + (type.enumValueIndex != 0 ? "  ·  " + type.enumDisplayNames[type.enumValueIndex] : "");
        page.isExpanded = EditorGUILayout.Foldout(page.isExpanded, resume, true, EditorStyles.foldout);
        if (GUILayout.Button(new GUIContent(pageApercu == i ? "● Aperçu" : "Aperçu", "Afficher cette page dans l'aperçu"),
                EditorStyles.miniButton, GUILayout.Width(62)))
            pageApercu = i;
        using (new EditorGUI.DisabledScope(i == 0))
            if (GUILayout.Button(new GUIContent("▲", "Monter"), EditorStyles.miniButtonLeft, GUILayout.Width(24)))
                return Deplacer(i, i - 1);
        using (new EditorGUI.DisabledScope(i == pages.arraySize - 1))
            if (GUILayout.Button(new GUIContent("▼", "Descendre"), EditorStyles.miniButtonMid, GUILayout.Width(24)))
                return Deplacer(i, i + 1);
        if (GUILayout.Button(new GUIContent("✕", "Supprimer la page"), EditorStyles.miniButtonRight, GUILayout.Width(24)))
        {
            if (EditorUtility.DisplayDialog("Supprimer la page", "Supprimer la page " + (i + 1) + " ?", "Supprimer", "Annuler"))
            {
                pages.DeleteArrayElementAtIndex(i);
                return Terminer();
            }
        }
        EditorGUILayout.EndHorizontal();

        if (page.isExpanded)
        {
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(texteP, new GUIContent("Texte"));
            SerializedProperty perso = page.FindPropertyRelative("tailleTextePerso");
            SerializedProperty taillePage = page.FindPropertyRelative("tailleTexte");
            EditorGUILayout.BeginHorizontal();
            bool avant = perso.boolValue;
            EditorGUILayout.PropertyField(perso, new GUIContent("Taille du texte perso.",
                "Décoché : la page utilise la taille du texte du tutoriel (section Texte)."));
            // À l'activation, on part de la taille du tutoriel
            if (!avant && perso.boolValue) taillePage.floatValue = tailleTexte.floatValue;
            EditorGUILayout.EndHorizontal();
            if (perso.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(taillePage, new GUIContent("Taille"));
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.PropertyField(type, new GUIContent("Média"));
            if (EditorGUI.EndChangeCheck()) pageApercu = i;

            switch ((TypeMedia)type.enumValueIndex)
            {
                case TypeMedia.Image:
                    EditorGUILayout.PropertyField(page.FindPropertyRelative("image"), new GUIContent("Image"));
                    break;
                case TypeMedia.Gif:
                    DessinerChampsGif(page, i);
                    break;
                case TypeMedia.Video:
                    EditorGUILayout.PropertyField(page.FindPropertyRelative("video"), new GUIContent("Vidéo"));
                    EditorGUILayout.PropertyField(page.FindPropertyRelative("videoEnBoucle"), new GUIContent("En boucle"));
                    EditorGUILayout.PropertyField(page.FindPropertyRelative("videoAvecSon"), new GUIContent("Avec le son"));
                    EditorGUILayout.HelpBox("Format conseillé : .mp4 (H.264).", MessageType.None);
                    break;
            }

            if (type.enumValueIndex != 0)
            {
                if (string.IsNullOrWhiteSpace(texteP.stringValue))
                    EditorGUILayout.HelpBox("Pas de texte : le média occupe toute la zone.", MessageType.None);
                else
                {
                    EditorGUILayout.PropertyField(page.FindPropertyRelative("disposition"), new GUIContent("Position du média"));
                    EditorGUILayout.PropertyField(page.FindPropertyRelative("tailleMedia"), new GUIContent("Taille du média"));
                }
            }
        }
        EditorGUILayout.EndVertical();
        return true;
    }

    void DessinerChampsGif(SerializedProperty page, int index)
    {
        SerializedProperty source = page.FindPropertyRelative("gifSource");
        SerializedProperty images = page.FindPropertyRelative("imagesGif");

        EditorGUI.BeginChangeCheck();
        Object gif = EditorGUILayout.ObjectField(new GUIContent("Fichier GIF", "Glisse ici un fichier .gif du projet : ses images sont extraites automatiquement."),
            source.objectReferenceValue, typeof(Texture2D), false);
        bool change = EditorGUI.EndChangeCheck();

        string chemin = gif != null ? AssetDatabase.GetAssetPath(gif) : "";
        bool estGif = chemin.EndsWith(".gif", System.StringComparison.OrdinalIgnoreCase);
        if (change)
        {
            source.objectReferenceValue = gif;
            if (estGif) ConvertirPlusTard((ContenuTutoriel)target, index, chemin);
        }

        if (gif != null && !estGif)
            EditorGUILayout.HelpBox("Ce fichier n'est pas un .gif.", MessageType.Warning);
        else if (gif != null && GUILayout.Button("Extraire à nouveau les images du GIF", EditorStyles.miniButton))
            ConvertirPlusTard((ContenuTutoriel)target, index, chemin);

        EditorGUILayout.PropertyField(page.FindPropertyRelative("imagesParSeconde"), new GUIContent("Images par seconde"));
        EditorGUILayout.PropertyField(images, new GUIContent("Images (" + images.arraySize + ")",
            "Remplie automatiquement depuis le GIF. On peut aussi y glisser ses propres images, dans l'ordre."), true);
    }

    static void ConvertirPlusTard(ContenuTutoriel cible, int index, string chemin)
    {
        // Après le dessin de l'Inspector : la conversion importe des fichiers dans le projet
        EditorApplication.delayCall += () =>
        {
            ConvertisseurGif.Resultat r = ConvertisseurGif.Convertir(chemin);
            if (r == null || cible == null || cible.pages == null || index >= cible.pages.Count) return;
            Undo.RecordObject(cible, "Extraire les images du GIF");
            PageTutoriel page = cible.pages[index];
            page.typeMedia = TypeMedia.Gif;
            page.imagesGif = r.images;
            page.imagesParSeconde = Mathf.Round(r.imagesParSeconde * 10f) / 10f;
            EditorUtility.SetDirty(cible);
            AssetDatabase.SaveAssetIfDirty(cible);
        };
    }

    void AjouterPage()
    {
        int i = pages.arraySize;
        pages.arraySize++;
        SerializedProperty page = pages.GetArrayElementAtIndex(i);
        // Le nouvel élément copie le précédent : on le remet à zéro
        page.FindPropertyRelative("texte").stringValue = i == 0 ? texte.stringValue : "";
        page.FindPropertyRelative("tailleTextePerso").boolValue = false;
        page.FindPropertyRelative("tailleTexte").floatValue = tailleTexte.floatValue;
        page.FindPropertyRelative("typeMedia").enumValueIndex = 0;
        page.FindPropertyRelative("image").objectReferenceValue = null;
        page.FindPropertyRelative("imagesGif").arraySize = 0;
        page.FindPropertyRelative("imagesParSeconde").floatValue = 10f;
        page.FindPropertyRelative("video").objectReferenceValue = null;
        page.FindPropertyRelative("videoEnBoucle").boolValue = true;
        page.FindPropertyRelative("videoAvecSon").boolValue = false;
        page.FindPropertyRelative("disposition").enumValueIndex = 0;
        page.FindPropertyRelative("tailleMedia").floatValue = 0.55f;
        page.FindPropertyRelative("gifSource").objectReferenceValue = null;
        page.isExpanded = true;
        pageApercu = i;
    }

    bool Deplacer(int de, int vers)
    {
        pages.MoveArrayElement(de, vers);
        if (pageApercu == de) pageApercu = vers;
        return Terminer();
    }

    bool Terminer()
    {
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();
        serializedObject.ApplyModifiedProperties();
        GUIUtility.ExitGUI();
        return false;
    }

    // ------------------------------------------------------------ aperçu

    void LirePanneau()
    {
        if (panneauLu) return;
        panneauLu = true;
        GameObject prefab = Resources.Load<GameObject>("Tutoriels/PanneauTutoriel");
        TutorielPopUP popup = prefab != null ? prefab.GetComponent<TutorielPopUP>() : null;
        if (popup == null) return;

        tailleSansMedia = ((RectTransform)prefab.transform).sizeDelta;
        pourcentAvecMedia = popup.PourcentAvecMedia;
        if (popup.ContenuText != null)
        {
            RectTransform r = popup.ContenuText.rectTransform;
            texteOffsetMin = r.offsetMin;
            texteOffsetMax = r.offsetMax;
            couleurTexte = popup.ContenuText.color;
            if (r.parent is RectTransform parent) description = TutorielPopUP.Ancrage.De(parent);
        }
    }

    void DessinerApercu()
    {
        ContenuTutoriel c = (ContenuTutoriel)target;
        List<PageTutoriel> liste = c.PagesAffichees();
        pageApercu = Mathf.Clamp(pageApercu, 0, liste.Count - 1);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Aperçu", EditorStyles.boldLabel, GUILayout.Width(60));
        formatEcran = EditorGUILayout.Popup(formatEcran, NomsFormats, GUILayout.Width(100));
        GUILayout.FlexibleSpace();
        using (new EditorGUI.DisabledScope(pageApercu == 0))
            if (GUILayout.Button("◀", EditorStyles.miniButtonLeft, GUILayout.Width(28))) pageApercu--;
        GUILayout.Label("Page " + (pageApercu + 1) + " / " + liste.Count, EditorStyles.miniLabel, GUILayout.Width(70));
        using (new EditorGUI.DisabledScope(pageApercu >= liste.Count - 1))
            if (GUILayout.Button("▶", EditorStyles.miniButtonRight, GUILayout.Width(28))) pageApercu++;
        EditorGUILayout.EndHorizontal();

        // Écran du jeu, à l'échelle du canvas des tutoriels
        float ratio = RatiosFormats[Mathf.Clamp(formatEcran, 0, RatiosFormats.Length - 1)];
        Vector2 canvas = TutorielPopUP.TailleCanvas(ratio);
        float largeurDispo = EditorGUIUtility.currentViewWidth - 30f;
        Rect ecran = GUILayoutUtility.GetRect(largeurDispo, largeurDispo / ratio, GUILayout.ExpandWidth(false));
        ecran.x = (EditorGUIUtility.currentViewWidth - ecran.width) * 0.5f;
        float echelle = ecran.width / canvas.x;
        EditorGUI.DrawRect(ecran, CouleurEcran);
        GUI.Label(new Rect(ecran.x + 4, ecran.y + 2, 200, 16), NomsFormats[formatEcran], EditorStyles.whiteMiniLabel);

        Vector2 taille = TutorielPopUP.TailleFenetre(c, canvas, tailleSansMedia, pourcentAvecMedia);
        Rect zone = new Rect(ecran.center.x - taille.x * echelle * 0.5f, ecran.center.y - taille.y * echelle * 0.5f,
            taille.x * echelle, taille.y * echelle);

        PageTutoriel page = liste[pageApercu];
        bool aTexte = page != null && !string.IsNullOrWhiteSpace(page.texte);
        bool aMedia = page != null && page.AUnMedia;

        EditorGUI.DrawRect(zone, CouleurPanneau);

        // Titre
        GUIStyle styleTitre = new GUIStyle(EditorStyles.label)
        {
            fontSize = Mathf.Max(6, Mathf.RoundToInt(c.tailleTitre * echelle)),
            richText = true,
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Overflow
        };
        styleTitre.normal.textColor = couleurTexte;
        float largeurTitre = Mathf.Max(80f * echelle, styleTitre.CalcSize(new GUIContent(c.titre)).x + 16f * echelle);
        Rect fondTitre = new Rect(zone.x + 18f * echelle, zone.y + TutorielPopUP.MargeHautTitre * echelle,
            largeurTitre, TutorielPopUP.HauteurTitre(c.tailleTitre) * echelle);
        EditorGUI.DrawRect(fondTitre, CouleurBouton);
        GUI.Label(new Rect(fondTitre.x + 8f * echelle, fondTitre.y, fondTitre.width, fondTitre.height), c.titre, styleTitre);

        // Description : texte + média
        Rect desc = Placer(zone, TutorielPopUP.ZoneDescription(c, taille, description), echelle);
        EditorGUI.DrawRect(desc, CouleurDescription);

        TutorielPopUP.Ancrage ancrageMedia, ancrageTexte;
        TutorielPopUP.CalculerDisposition(page, aTexte, aMedia, texteOffsetMin, texteOffsetMax, out ancrageMedia, out ancrageTexte);
        if (aMedia) DessinerMedia(Placer(desc, ancrageMedia, echelle), page);
        if (aTexte || !aMedia)
        {
            GUIStyle styleTexte = new GUIStyle(EditorStyles.label)
            {
                fontSize = Mathf.Max(6, Mathf.RoundToInt(c.TailleTextePage(page) * echelle)),
                wordWrap = true,
                richText = true,
                alignment = AncreTexte(c.alignementHorizontal, c.alignementVertical)
            };
            styleTexte.normal.textColor = couleurTexte;
            GUI.Label(Placer(desc, ancrageTexte, echelle), page != null ? page.texte : "", styleTexte);
        }

        // Boutons
        GUIStyle styleBouton = new GUIStyle(EditorStyles.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Max(6, Mathf.RoundToInt(c.tailleTexteBoutons * echelle)),
            clipping = TextClipping.Overflow
        };
        styleBouton.normal.textColor = couleurTexte;
        float marge = TutorielPopUP.MargeBouton;
        Rect bouton = new Rect(zone.xMax - (marge + c.largeurBoutons) * echelle, zone.yMax - (marge + c.hauteurBoutons) * echelle,
            c.largeurBoutons * echelle, c.hauteurBoutons * echelle);
        EditorGUI.DrawRect(bouton, CouleurBouton);
        bool derniere = pageApercu >= liste.Count - 1;
        string fin = string.IsNullOrWhiteSpace(c.texteBoutonFermer) ? "Continuer" : c.texteBoutonFermer;
        GUI.Label(bouton, derniere ? fin : "Suivant", styleBouton);
        if (liste.Count > 1)
        {
            float largeurIndicateur = TutorielPopUP.LargeurIndicateurPage;
            GUI.Label(new Rect(zone.center.x - largeurIndicateur * 0.5f * echelle, bouton.y, largeurIndicateur * echelle, bouton.height),
                (pageApercu + 1) + " / " + liste.Count, styleBouton);
            if (pageApercu > 0)
            {
                Rect precedent = new Rect(zone.x + marge * echelle, bouton.y, bouton.width, bouton.height);
                EditorGUI.DrawRect(precedent, CouleurBouton);
                GUI.Label(precedent, "Précédent", styleBouton);
            }
        }

        GererRedimensionnement(c, zone, ecran);

        EditorGUILayout.LabelField("Tire le coin orange pour redimensionner la fenêtre. Aperçu approximatif : "
                                   + "en jeu, le texte rétrécit s'il ne rentre pas.", EditorStyles.centeredGreyMiniLabel);
    }

    /// <summary>Poignée en bas à droite de la fenêtre : la tirer change la taille (en % de l'écran).</summary>
    void GererRedimensionnement(ContenuTutoriel c, Rect zone, Rect ecran)
    {
        Rect poignee = new Rect(zone.xMax - 7f, zone.yMax - 7f, 14f, 14f);
        EditorGUI.DrawRect(poignee, CouleurPoignee);
        EditorGUIUtility.AddCursorRect(poignee, MouseCursor.ResizeUpLeft);

        int id = GUIUtility.GetControlID(FocusType.Passive);
        Event e = Event.current;
        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown:
                if (e.button == 0 && poignee.Contains(e.mousePosition))
                {
                    GUIUtility.hotControl = id;
                    e.Use();
                }
                break;
            case EventType.MouseDrag:
                if (GUIUtility.hotControl != id) break;
                // La fenêtre est centrée : sa demi-largeur va du centre à la souris
                float largeur = Mathf.Abs(e.mousePosition.x - ecran.center.x) * 2f / ecran.width * 100f;
                float hauteur = Mathf.Abs(e.mousePosition.y - ecran.center.y) * 2f / ecran.height * 100f;
                serializedObject.Update();
                tailleAutomatique.boolValue = false;
                largeurPourcent.floatValue = Mathf.Clamp(Mathf.Round(largeur), 20f, 100f);
                hauteurPourcent.floatValue = Mathf.Clamp(Mathf.Round(hauteur), 20f, 100f);
                serializedObject.ApplyModifiedProperties();
                e.Use();
                Repaint();
                break;
            case EventType.MouseUp:
                if (GUIUtility.hotControl == id)
                {
                    GUIUtility.hotControl = 0;
                    e.Use();
                }
                break;
        }
    }

    static TextAnchor AncreTexte(AlignementHorizontal h, AlignementVertical v)
    {
        int colonne = h == AlignementHorizontal.Centre ? 1 : h == AlignementHorizontal.Droite ? 2 : 0;
        int ligne = v == AlignementVertical.Haut ? 0 : v == AlignementVertical.Bas ? 2 : 1;
        return (TextAnchor)(ligne * 3 + colonne);
    }

    /// <summary>Rectangle écran d'un élément ancré dans « parent » (mêmes règles que les RectTransform).</summary>
    static Rect Placer(Rect parent, TutorielPopUP.Ancrage a, float echelle)
    {
        float xMin = parent.x + a.ancreMin.x * parent.width + a.offsetMin.x * echelle;
        float xMax = parent.x + a.ancreMax.x * parent.width + a.offsetMax.x * echelle;
        float yMax = parent.yMax - a.ancreMin.y * parent.height - a.offsetMin.y * echelle;   // bas
        float yMin = parent.yMax - a.ancreMax.y * parent.height - a.offsetMax.y * echelle;   // haut
        return Rect.MinMaxRect(xMin, yMin, Mathf.Max(xMin, xMax), Mathf.Max(yMin, yMax));
    }

    static void DessinerMedia(Rect r, PageTutoriel page)
    {
        switch (page.typeMedia)
        {
            case TypeMedia.Image:
                DessinerSprite(r, page.image);
                break;
            case TypeMedia.Gif:
                int n = page.imagesGif.Count;
                int index = (int)(EditorApplication.timeSinceStartup * Mathf.Max(0.1f, page.imagesParSeconde)) % n;
                DessinerSprite(r, page.imagesGif[index]);
                break;
            case TypeMedia.Video:
                DessinerVideo(r, page.video);
                break;
        }
    }

    static void DessinerSprite(Rect r, Sprite s)
    {
        if (s == null || s.texture == null) return;
        Texture2D t = s.texture;
        Rect tr = s.textureRect;
        Rect ajuste = Ajuster(r, tr.width / tr.height);
        GUI.DrawTextureWithTexCoords(ajuste, t,
            new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height));
    }

    static void DessinerVideo(Rect r, VideoClip clip)
    {
        Texture apercu = AssetPreview.GetAssetPreview(clip);
        if (apercu == null) apercu = AssetPreview.GetMiniThumbnail(clip);
        float ratio = clip.height > 0 ? (float)clip.width / clip.height : 16f / 9f;
        Rect ajuste = Ajuster(r, ratio);
        EditorGUI.DrawRect(ajuste, new Color(0.15f, 0.15f, 0.15f));
        if (apercu != null) GUI.DrawTexture(ajuste, apercu, ScaleMode.ScaleToFit);
        GUIStyle s = new GUIStyle(EditorStyles.whiteLabel) { alignment = TextAnchor.LowerCenter, fontSize = 10 };
        GUI.Label(ajuste, "▶ " + clip.name + " (lue en jeu)", s);
    }

    static Rect Ajuster(Rect r, float ratio)
    {
        if (r.width <= 0f || r.height <= 0f || ratio <= 0f) return r;
        float w = r.width, h = w / ratio;
        if (h > r.height) { h = r.height; w = h * ratio; }
        return new Rect(r.x + (r.width - w) * 0.5f, r.y + (r.height - h) * 0.5f, w, h);
    }
}
