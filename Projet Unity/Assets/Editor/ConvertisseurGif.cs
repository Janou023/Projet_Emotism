using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Unity n'importe que la première image d'un GIF. Cet outil lit le fichier .gif et enregistre
/// chacune de ses images en PNG (dossier « NomDuGif_images » à côté du GIF), importées en Sprite.
/// Utilisé automatiquement par l'Inspector des tutoriels quand on y glisse un GIF.
/// </summary>
public static class ConvertisseurGif
{
    const int ImagesMax = 300;

    public class Resultat
    {
        public List<Sprite> images = new List<Sprite>();
        public float imagesParSeconde = 10f;
    }

    /// <summary>Convertit le GIF (chemin du projet, ex. « Assets/…/anim.gif »). Renvoie null en cas d'erreur.</summary>
    public static Resultat Convertir(string cheminGif)
    {
        if (string.IsNullOrEmpty(cheminGif) || !cheminGif.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("[GIF] Le fichier choisi n'est pas un .gif : " + cheminGif);
            return null;
        }

        List<DecodeurGif.ImageGif> images;
        int largeur, hauteur;
        try
        {
            images = DecodeurGif.Decoder(File.ReadAllBytes(cheminGif), out largeur, out hauteur);
        }
        catch (Exception e)
        {
            Debug.LogError("[GIF] Lecture impossible de " + cheminGif + " : " + e.Message);
            return null;
        }
        if (images.Count == 0)
        {
            Debug.LogError("[GIF] Aucune image trouvée dans " + cheminGif);
            return null;
        }

        // GIF trop long : on garde une image sur « pas » (la durée totale reste la même)
        int pas = Mathf.CeilToInt(images.Count / (float)ImagesMax);
        if (pas > 1)
            Debug.LogWarning("[GIF] " + images.Count + " images : seule 1 image sur " + pas + " est gardée.");

        string dossierGif = Path.GetDirectoryName(cheminGif).Replace('\\', '/');
        string nom = Path.GetFileNameWithoutExtension(cheminGif);
        string dossier = dossierGif + "/" + nom + "_images";
        if (AssetDatabase.IsValidFolder(dossier))
            foreach (string ancien in AssetDatabase.FindAssets("t:Texture2D", new[] { dossier }))
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(ancien));
        else
            AssetDatabase.CreateFolder(dossierGif, nom + "_images");

        List<string> chemins = new List<string>();
        float dureeTotale = 0f;
        Texture2D tex = new Texture2D(largeur, hauteur, TextureFormat.RGBA32, false);
        try
        {
            for (int i = 0; i < images.Count; i += pas)
            {
                tex.SetPixels32(images[i].pixels);
                tex.Apply();
                string chemin = dossier + "/" + nom + "_" + (chemins.Count).ToString("000") + ".png";
                File.WriteAllBytes(chemin, tex.EncodeToPNG());
                chemins.Add(chemin);
            }
            foreach (DecodeurGif.ImageGif image in images) dureeTotale += image.duree;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tex);
        }

        AssetDatabase.Refresh();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string chemin in chemins)
            {
                TextureImporter importeur = (TextureImporter)AssetImporter.GetAtPath(chemin);
                if (importeur == null) continue;
                importeur.textureType = TextureImporterType.Sprite;
                importeur.spriteImportMode = SpriteImportMode.Single;
                importeur.mipmapEnabled = false;
                importeur.alphaIsTransparency = true;
                importeur.npotScale = TextureImporterNPOTScale.None;
                importeur.textureCompression = TextureImporterCompression.CompressedHQ;
                importeur.SaveAndReimport();
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        Resultat resultat = new Resultat();
        foreach (string chemin in chemins)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(chemin);
            if (sprite != null) resultat.images.Add(sprite);
        }
        resultat.imagesParSeconde = dureeTotale > 0f ? Mathf.Max(0.1f, chemins.Count / dureeTotale) : 10f;
        Debug.Log("[GIF] " + nom + " : " + resultat.images.Count + " images, "
                  + resultat.imagesParSeconde.ToString("0.#") + " images/s, dans " + dossier);
        return resultat;
    }
}

/// <summary>Lecteur de fichiers GIF (format GIF87a / GIF89a, animations comprises).</summary>
public static class DecodeurGif
{
    public class ImageGif
    {
        public Color32[] pixels;   // de bas en haut, comme Texture2D
        public float duree;        // en secondes
    }

    public static List<ImageGif> Decoder(byte[] d, out int largeur, out int hauteur)
    {
        if (d.Length < 13 || d[0] != 'G' || d[1] != 'I' || d[2] != 'F')
            throw new Exception("en-tête GIF invalide");

        int p = 6;
        largeur = d[p] | (d[p + 1] << 8);
        hauteur = d[p + 2] | (d[p + 3] << 8);
        int infos = d[p + 4];
        p += 7;

        Color32[] paletteGlobale = null;
        if ((infos & 0x80) != 0) paletteGlobale = LirePalette(d, ref p, 2 << (infos & 7));

        Color32[] ecran = new Color32[largeur * hauteur];   // transparent au départ
        List<ImageGif> images = new List<ImageGif>();

        int disposition = 0;
        int indexTransparent = -1;
        float delai = 0.1f;

        while (p < d.Length)
        {
            int bloc = d[p++];
            if (bloc == 0x3B) break;   // fin du fichier

            if (bloc == 0x21)          // extension
            {
                int type = d[p++];
                if (type == 0xF9 && p + 5 < d.Length)   // contrôle graphique : délai, transparence
                {
                    int champs = d[p + 1];
                    disposition = (champs >> 2) & 7;
                    int centiemes = d[p + 2] | (d[p + 3] << 8);
                    indexTransparent = (champs & 1) != 0 ? d[p + 4] : -1;
                    delai = centiemes <= 1 ? 0.1f : centiemes / 100f;   // comme les navigateurs
                }
                p = SauterSousBlocs(d, p);
                continue;
            }

            if (bloc != 0x2C) break;   // bloc inconnu : on s'arrête là

            int ix = d[p] | (d[p + 1] << 8);
            int iy = d[p + 2] | (d[p + 3] << 8);
            int il = d[p + 4] | (d[p + 5] << 8);
            int ih = d[p + 6] | (d[p + 7] << 8);
            int infosImage = d[p + 8];
            p += 9;

            Color32[] palette = paletteGlobale;
            if ((infosImage & 0x80) != 0) palette = LirePalette(d, ref p, 2 << (infosImage & 7));
            bool entrelace = (infosImage & 0x40) != 0;

            int tailleCodeMin = d[p++];
            List<byte> donnees = new List<byte>();
            while (p < d.Length)
            {
                int n = d[p++];
                if (n == 0) break;
                for (int i = 0; i < n && p + i < d.Length; i++) donnees.Add(d[p + i]);
                p += n;
            }

            byte[] indices = DecoderLzw(donnees, tailleCodeMin, il * ih);
            Color32[] avant = disposition == 3 ? (Color32[])ecran.Clone() : null;
            int[] lignes = entrelace ? LignesEntrelacees(ih) : null;

            if (palette != null)
            {
                for (int ligne = 0; ligne < ih; ligne++)
                {
                    int y = iy + (lignes != null ? lignes[ligne] : ligne);
                    if (y < 0 || y >= hauteur) continue;
                    int destination = (hauteur - 1 - y) * largeur;
                    for (int colonne = 0; colonne < il; colonne++)
                    {
                        int x = ix + colonne;
                        if (x < 0 || x >= largeur) continue;
                        int index = indices[ligne * il + colonne];
                        if (index == indexTransparent || index >= palette.Length) continue;
                        ecran[destination + x] = palette[index];
                    }
                }
            }

            images.Add(new ImageGif { pixels = (Color32[])ecran.Clone(), duree = delai });

            if (disposition == 2)          // effacer la zone de l'image
            {
                for (int y = iy; y < iy + ih && y < hauteur; y++)
                    for (int x = ix; x < ix + il && x < largeur; x++)
                        ecran[(hauteur - 1 - y) * largeur + x] = new Color32(0, 0, 0, 0);
            }
            else if (disposition == 3 && avant != null)   // revenir à l'image précédente
            {
                ecran = avant;
            }

            disposition = 0;
            indexTransparent = -1;
            delai = 0.1f;
        }

        return images;
    }

    static Color32[] LirePalette(byte[] d, ref int p, int n)
    {
        Color32[] palette = new Color32[n];
        for (int i = 0; i < n && p + 2 < d.Length; i++, p += 3)
            palette[i] = new Color32(d[p], d[p + 1], d[p + 2], 255);
        return palette;
    }

    static int SauterSousBlocs(byte[] d, int p)
    {
        while (p < d.Length)
        {
            int n = d[p++];
            if (n == 0) break;
            p += n;
        }
        return p;
    }

    static int[] LignesEntrelacees(int hauteur)
    {
        int[] lignes = new int[hauteur];
        int[] debut = { 0, 4, 2, 1 };
        int[] pas = { 8, 8, 4, 2 };
        int i = 0;
        for (int passe = 0; passe < 4; passe++)
            for (int y = debut[passe]; y < hauteur && i < hauteur; y += pas[passe])
                lignes[i++] = y;
        return lignes;
    }

    static byte[] DecoderLzw(List<byte> donnees, int tailleCodeMin, int nbPixels)
    {
        byte[] sortie = new byte[nbPixels];
        int codeEffacer = 1 << tailleCodeMin;
        int codeFin = codeEffacer + 1;
        int tailleCode = tailleCodeMin + 1;
        int masque = (1 << tailleCode) - 1;
        int prochain = codeEffacer + 2;

        short[] prefixe = new short[4096];
        byte[] suffixe = new byte[4096];
        byte[] premier = new byte[4096];
        for (int i = 0; i < codeEffacer && i < 4096; i++)
        {
            prefixe[i] = -1;
            suffixe[i] = (byte)i;
            premier[i] = (byte)i;
        }
        byte[] pile = new byte[4097];

        int bits = 0, accumulateur = 0, position = 0, ancien = -1, ecrits = 0;
        while (ecrits < nbPixels)
        {
            while (bits < tailleCode)
            {
                if (position >= donnees.Count) return sortie;
                accumulateur |= donnees[position++] << bits;
                bits += 8;
            }
            int code = accumulateur & masque;
            accumulateur >>= tailleCode;
            bits -= tailleCode;

            if (code == codeEffacer)
            {
                tailleCode = tailleCodeMin + 1;
                masque = (1 << tailleCode) - 1;
                prochain = codeEffacer + 2;
                ancien = -1;
                continue;
            }
            if (code == codeFin) break;

            if (ancien == -1)
            {
                if (code >= codeEffacer) break;   // données invalides
                sortie[ecrits++] = suffixe[code];
                ancien = code;
                continue;
            }
            if (code > prochain) break;   // données invalides

            int sp = 0;
            int c = code;
            if (code == prochain)   // cas « KwKwK » : le code n'existe pas encore
            {
                pile[sp++] = premier[ancien];
                c = ancien;
            }
            while (c >= codeEffacer && sp < pile.Length - 1)
            {
                pile[sp++] = suffixe[c];
                c = prefixe[c];
            }
            pile[sp++] = suffixe[c];
            byte premierCaractere = suffixe[c];

            while (sp > 0 && ecrits < nbPixels) sortie[ecrits++] = pile[--sp];

            if (prochain < 4096)
            {
                prefixe[prochain] = (short)ancien;
                suffixe[prochain] = premierCaractere;
                premier[prochain] = premier[ancien];
                prochain++;
                if (prochain > masque && tailleCode < 12)
                {
                    tailleCode++;
                    masque = (1 << tailleCode) - 1;
                }
            }
            ancien = code;
        }
        return sortie;
    }
}
