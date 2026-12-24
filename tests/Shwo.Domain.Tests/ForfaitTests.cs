using Shwo.Domain.Plateforme;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests;

public class ForfaitTests
{
    private static readonly LimitesForfait Limites = new(Etudiants: 100, Comptes: 5, Emplacements: 1, EmailsParMois: 500, SmsParMois: 0);

    private static ReglagesForfait Reglages(
        string nom = "Essentiel", decimal? prixMensuel = null, decimal? prixImport = null, LimitesForfait? limites = null) =>
        new(nom, "Pour un centre qui démarre", Prix(prixMensuel), Prix(prixImport), limites ?? Limites, "Support par e-mail");

    private static Montant? Prix(decimal? valeur) => valeur is null ? null : Montant.Creer(valeur.Value);

    [Fact]
    public void Un_nouveau_forfait_est_masque_et_son_prix_peut_rester_a_fixer()
    {
        Forfait forfait = Forfait.Creer(Reglages(nom: "  Essentiel "), ordre: 1);

        Assert.Equal("Essentiel", forfait.Nom);
        Assert.Null(forfait.PrixMensuel);
        Assert.False(forfait.Publie);
        Assert.False(forfait.MisEnAvant);
        Assert.Equal(Limites, forfait.Limites);
    }

    [Fact]
    public void Une_limite_absente_veut_dire_illimite()
    {
        LimitesForfait sansLimite = new(null, null, null, null, null);

        Assert.Equal(sansLimite, Forfait.Creer(Reglages(limites: sansLimite), 1).Limites);
    }

    [Fact]
    public void Un_centre_a_toujours_au_moins_un_etudiant_un_compte_et_un_emplacement()
    {
        Assert.Throws<ArgumentException>(() => Forfait.Creer(Reglages(limites: Limites with { Etudiants = 0 }), 1));
        Assert.Throws<ArgumentException>(() => Forfait.Creer(Reglages(limites: Limites with { Comptes = 0 }), 1));
        Assert.Throws<ArgumentException>(() => Forfait.Creer(Reglages(limites: Limites with { Emplacements = 0 }), 1));
        Assert.Throws<ArgumentException>(() => Forfait.Creer(Reglages(limites: Limites with { EmailsParMois = -1 }), 1));
        Assert.Throws<ArgumentException>(() => Forfait.Creer(Reglages(limites: Limites with { SmsParMois = -1 }), 1));
    }

    [Fact]
    public void Un_prix_demesure_est_une_faute_de_frappe()
    {
        Assert.Throws<ArgumentException>(() => Forfait.Creer(Reglages(prixMensuel: Forfait.PrixMax + 1), 1));
        Assert.Throws<ArgumentException>(() => Forfait.Creer(Reglages(prixImport: Forfait.PrixMax + 1), 1));
        Assert.Equal(Forfait.PrixMax, Forfait.Creer(Reglages(prixMensuel: Forfait.PrixMax), 1).PrixMensuel!.Valeur);
    }

    [Fact]
    public void Une_modification_refusee_ne_change_rien()
    {
        Forfait forfait = Forfait.Creer(Reglages(prixMensuel: 25_000), 1);

        Assert.Throws<ArgumentException>(
            () => forfait.Modifier(Reglages(nom: "Autre", prixMensuel: 30_000, limites: Limites with { Etudiants = 0 })));

        Assert.Equal("Essentiel", forfait.Nom);
        Assert.Equal(25_000, forfait.PrixMensuel!.Valeur);
    }
}
