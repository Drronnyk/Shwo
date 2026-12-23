using Shwo.Domain.Common;

namespace Shwo.Domain.Sessions;

/// <summary>
/// Un moment de la journée où le centre donne cours : « Matin, de 8 h à 10 h 30 ». Le directeur crée les siens dans
/// les Paramètres ; chaque session en choisit un, puis ses jours de la semaine.
/// </summary>
/// <remarks>
/// Changer ses heures vaut pour toutes les sessions qui l'utilisent. Un créneau n'est jamais supprimé : retiré,
/// il reste affiché sur ses sessions, mais une nouvelle session ne peut plus le choisir.
/// </remarks>
public sealed class Creneau : Entite
{
    public const int LongueurMaxNom = 50;

    public string Nom { get; private set; }

    public TimeOnly HeureDebut { get; private set; }

    public TimeOnly HeureFin { get; private set; }

    public bool Actif { get; private set; }

    private Creneau(string nom, TimeOnly heureDebut, TimeOnly heureFin)
    {
        Nom = nom;
        HeureDebut = heureDebut;
        HeureFin = heureFin;
        Actif = true;
    }

    public static Creneau Creer(string nom, TimeOnly heureDebut, TimeOnly heureFin) =>
        new(Verifier(nom, heureDebut, heureFin), heureDebut, heureFin);

    public void Modifier(string nom, TimeOnly heureDebut, TimeOnly heureFin)
    {
        Nom = Verifier(nom, heureDebut, heureFin);
        HeureDebut = heureDebut;
        HeureFin = heureFin;
    }

    public void Retirer()
    {
        if (!Actif)
        {
            throw new InvalidOperationException("Ce créneau est déjà retiré.");
        }

        Actif = false;
    }

    public void Remettre()
    {
        if (Actif)
        {
            throw new InvalidOperationException("Ce créneau est déjà proposé.");
        }

        Actif = true;
    }

    private static string Verifier(string nom, TimeOnly heureDebut, TimeOnly heureFin)
    {
        string nomValide = Garde.TexteObligatoire(nom, "Le nom du créneau", LongueurMaxNom, nameof(nom));
        if (heureFin <= heureDebut)
        {
            throw new ArgumentException("Le créneau doit finir après avoir commencé.", nameof(heureFin));
        }

        return nomValide;
    }
}
