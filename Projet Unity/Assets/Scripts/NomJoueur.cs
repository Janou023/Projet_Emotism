using System;
using System.Text.RegularExpressions;

/// <summary>
/// Point d'accès unique au prénom du joueur (saisi au début du jeu, enregistré dans la sauvegarde).
/// - NomJoueur.Obtenir()  : le prénom, ou « Moi » tant qu'il n'a pas été choisi.
/// - NomJoueur.Appliquer(texte) : remplace {joueur} (ou [joueur], &lt;joueur&gt;, {nom}) dans un texte de dialogue.
/// - NomJoueur.EstLePersonnageJoueur(nom) : vrai pour les personnages « joueur » / « moi » des fichiers JSON,
///   dont le nom affiché doit être remplacé par le prénom.
/// Dans les JSON, écrire par exemple : "Salut {joueur} !".
/// </summary>
public static class NomJoueur
{
    public const string NomParDefaut = "Moi";
    public const int LongueurMax = 20;

    static readonly Regex Marqueur = new Regex(
        @"[\{\[<](joueur|nom)[\}\]>]", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool EstDefini =>
        ProgressManager.Instance != null
        && !string.IsNullOrWhiteSpace(ProgressManager.Instance.Data.nom_joueur);

    /// <summary>Prénom choisi par le joueur, sinon « défaut » (« Moi » si rien n'est précisé).</summary>
    public static string Obtenir(string defaut = NomParDefaut)
    {
        if (EstDefini) return ProgressManager.Instance.Data.nom_joueur;
        return string.IsNullOrWhiteSpace(defaut) ? NomParDefaut : defaut;
    }

    /// <summary>Enregistre le prénom (nettoyé et limité en longueur). Renvoie false s'il est vide.</summary>
    public static bool Definir(string nom)
    {
        if (ProgressManager.Instance == null) return false;
        string propre = Nettoyer(nom);
        if (propre.Length == 0) return false;
        ProgressManager.Instance.SetPlayerName(propre);
        return true;
    }

    public static string Nettoyer(string nom)
    {
        if (string.IsNullOrWhiteSpace(nom)) return "";
        // Pas de balises TMP saisies par le joueur ni d'espaces multiples
        string propre = Regex.Replace(nom, @"[<>]", "");
        propre = Regex.Replace(propre.Trim(), @"\s+", " ");
        if (propre.Length > LongueurMax) propre = propre.Substring(0, LongueurMax).TrimEnd();
        return propre;
    }

    /// <summary>Remplace les marqueurs {joueur} / {nom} d'un texte par le prénom du joueur.</summary>
    public static string Appliquer(string texte, string defaut = NomParDefaut)
    {
        if (string.IsNullOrEmpty(texte)) return texte;
        if (texte.IndexOf('{') < 0 && texte.IndexOf('[') < 0 && texte.IndexOf('<') < 0) return texte;
        string nom = Obtenir(defaut);
        return Marqueur.Replace(texte, nom);
    }

    /// <summary>Vrai pour le personnage « joueur » ou « moi » des JSON : son nom affiché est le prénom choisi.</summary>
    public static bool EstLePersonnageJoueur(string nomPersonnage)
    {
        if (string.IsNullOrWhiteSpace(nomPersonnage)) return false;
        string cle = ProgressData.Normalize(nomPersonnage);
        return cle == "joueur" || cle == "moi";
    }

    /// <summary>Nom à afficher pour un personnage : le prénom du joueur, ou le nom du personnage tel quel.</summary>
    public static string NomAffiche(string nomPersonnage, string defaut = NomParDefaut)
    {
        return EstLePersonnageJoueur(nomPersonnage) ? Obtenir(defaut) : nomPersonnage;
    }
}
