namespace Shwo.Domain.ValueObjects;

/// <summary>Le dernier diplôme obtenu, du système francophone ou son équivalent anglophone.</summary>
public enum NiveauEtudes
{
    Aucun = 1,

    /// <summary>CEP ou First School Leaving Certificate.</summary>
    Cep = 2,

    /// <summary>BEPC, CAP ou GCE O Level.</summary>
    Bepc = 3,

    Probatoire = 4,

    /// <summary>Baccalauréat ou GCE A Level.</summary>
    Baccalaureat = 5,

    /// <summary>BTS, DUT ou HND.</summary>
    BacPlus2 = 6,

    Licence = 7,
    Master = 8,
    Doctorat = 9,
}
