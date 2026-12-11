using System.Globalization;
using System.Text;
using System.Text.Json;

namespace LeonidaSaveEditor.Format;

internal enum GenreJson { Objet, Tableau, Texte, Nombre, Vrai, Faux, Nul }

/// <summary>
/// Nœud JSON qui garde sa position exacte dans le texte d'origine. Toute
/// modification se fait en remplaçant ces octets-là et rien d'autre : la mise
/// en forme du jeu et les grands entiers (64 bits) restent intacts.
/// </summary>
internal sealed class NoeudJson
{
    public GenreJson Genre { get; init; }
    public int Debut { get; init; }
    public int Fin { get; set; }
    public NoeudJson? Parent { get; init; }
    public string? Cle { get; init; }
    public int Indice { get; init; }
    public List<NoeudJson>? Enfants { get; set; }

    public bool EstPrimitif => Genre is not (GenreJson.Objet or GenreJson.Tableau);

    public NoeudJson? this[string cle] => Enfants?.FirstOrDefault(e => e.Cle == cle);
    public NoeudJson? this[int i] => Enfants is { } e && i >= 0 && i < e.Count ? e[i] : null;

    /// <summary>Le tableau de colonne : soit un tableau, soit un objet { "$data": [...] }.</summary>
    public NoeudJson? Colonne => Genre == GenreJson.Tableau ? this : this["$data"];

    public string Chemin
    {
        get
        {
            var parts = new List<string>();
            for (var n = this; n?.Parent != null; n = n.Parent)
                parts.Add(n.Cle ?? $"[{n.Indice}]");
            parts.Reverse();
            return string.Join(" › ", parts);
        }
    }
}

/// <summary>Document JSON analysé à l'octet près, avec ses modifications en attente.</summary>
internal sealed class DocumentJson
{
    public byte[] Octets { get; }
    public NoeudJson Racine { get; }
    private readonly Dictionary<NoeudJson, byte[]> _modifs = [];

    public DocumentJson(byte[] octets)
    {
        Octets = octets;
        int pos = 0;
        Racine = Analyser(ref pos, null, null, 0);
        Espaces(ref pos);
        if (pos != octets.Length) throw new FormatException("Texte en trop après le document JSON.");
    }

    public int NombreModifs => _modifs.Count;
    public IReadOnlyDictionary<NoeudJson, byte[]> Modifs => _modifs;

    public string TexteOriginal(NoeudJson n) => Encoding.UTF8.GetString(Octets, n.Debut, n.Fin - n.Debut);

    public string Texte(NoeudJson n) =>
        _modifs.TryGetValue(n, out var m) ? Encoding.UTF8.GetString(m) : TexteOriginal(n);

    public bool EstModifie(NoeudJson n) => _modifs.ContainsKey(n);

    /// <summary>Valeur affichable d'un primitif (texte décodé, nombre tel quel).</summary>
    public string Valeur(NoeudJson n) => n.Genre == GenreJson.Texte
        ? JsonSerializer.Deserialize<string>(Texte(n)) ?? ""
        : Texte(n);

    public long? Entier(NoeudJson? n) =>
        n is { Genre: GenreJson.Nombre } && long.TryParse(Texte(n), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v) ? v : null;

    public double? Reel(NoeudJson? n) =>
        n is { Genre: GenreJson.Nombre } && double.TryParse(Texte(n), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;

    /// <summary>
    /// Remplace un primitif par une nouvelle valeur saisie, en gardant son genre
    /// (entier, réel, booléen, texte). Lève une exception si la saisie ne convient pas.
    /// </summary>
    public void Modifier(NoeudJson n, string saisie)
    {
        if (!n.EstPrimitif) throw new InvalidOperationException("Seule une valeur simple se modifie.");
        saisie = saisie.Trim();
        string texte;
        switch (n.Genre)
        {
            case GenreJson.Vrai or GenreJson.Faux:
                texte = saisie.ToLowerInvariant() switch
                {
                    "true" or "vrai" or "oui" or "1" => "true",
                    "false" or "faux" or "non" or "0" => "false",
                    _ => throw new FormatException("Valeur attendue : vrai ou faux.")
                };
                break;
            case GenreJson.Nombre:
                string orig = TexteOriginal(n);
                bool reel = orig.Contains('.') || orig.Contains('e') || orig.Contains('E');
                saisie = saisie.Replace(" ", "").Replace(" ", "").Replace(" ", "");
                if (reel)
                {
                    if (!double.TryParse(saisie.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) || !double.IsFinite(d))
                        throw new FormatException("Nombre décimal attendu.");
                    int decimales = orig.Contains('.') ? orig.Length - orig.IndexOf('.') - 1 : 6;
                    texte = d.ToString("F" + Math.Clamp(decimales, 1, 9), CultureInfo.InvariantCulture);
                }
                else
                {
                    bool nonSigne = !orig.StartsWith('-') && ulong.TryParse(orig, out var u) && u > long.MaxValue;
                    if (nonSigne)
                    {
                        if (!ulong.TryParse(saisie, NumberStyles.None, CultureInfo.InvariantCulture, out var uu))
                            throw new FormatException("Nombre entier positif attendu.");
                        texte = uu.ToString(CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        if (!long.TryParse(saisie, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var l))
                            throw new FormatException("Nombre entier attendu.");
                        texte = l.ToString(CultureInfo.InvariantCulture);
                    }
                }
                break;
            case GenreJson.Texte:
                texte = JsonSerializer.Serialize(saisie, new JsonSerializerOptions
                {
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                });
                break;
            default:
                throw new InvalidOperationException("Une valeur nulle ne se modifie pas.");
        }

        if (texte == TexteOriginal(n)) _modifs.Remove(n);
        else _modifs[n] = Encoding.UTF8.GetBytes(texte);
    }

    /// <summary>
    /// Remplace un nœud entier (un tableau qu'on allonge, par exemple) par un
    /// texte JSON déjà formé. Refusé si une modification en attente est dedans.
    /// </summary>
    public void ModifierBrut(NoeudJson n, string json)
    {
        if (_modifs.Keys.Any(m => m != n && m.Debut < n.Fin && m.Fin > n.Debut))
            throw new InvalidOperationException("Une modification en attente touche déjà cette partie de la sauvegarde.");
        _modifs[n] = Encoding.UTF8.GetBytes(json);
    }

    public void Annuler(NoeudJson n) => _modifs.Remove(n);
    public void ToutAnnuler() => _modifs.Clear();

    /// <summary>Parcourt tout l'arbre (profondeur d'abord).</summary>
    public IEnumerable<NoeudJson> Tous()
    {
        var pile = new Stack<NoeudJson>();
        pile.Push(Racine);
        while (pile.Count > 0)
        {
            var n = pile.Pop();
            yield return n;
            if (n.Enfants != null)
                for (int i = n.Enfants.Count - 1; i >= 0; i--) pile.Push(n.Enfants[i]);
        }
    }

    /// <summary>Tous les nœuds portant cette clé, où qu'ils soient.</summary>
    public List<NoeudJson> Chercher(string cle) => Tous().Where(n => n.Cle == cle).ToList();

    /// <summary>Remplacements à faire dans le texte, triés par position.</summary>
    public List<(int Debut, int Fin, byte[] Octets)> Remplacements() =>
        _modifs.Select(kv => (kv.Key.Debut, kv.Key.Fin, kv.Value)).OrderBy(r => r.Debut).ToList();

    public byte[] Appliquer()
    {
        var r = Remplacements();
        var sortie = new MemoryStream(Octets.Length + 1024);
        int lu = 0;
        foreach (var (debut, fin, octets) in r)
        {
            sortie.Write(Octets, lu, debut - lu);
            sortie.Write(octets);
            lu = fin;
        }
        sortie.Write(Octets, lu, Octets.Length - lu);
        return sortie.ToArray();
    }

    // ---- Analyse ----

    private void Espaces(ref int p)
    {
        while (p < Octets.Length && Octets[p] is 9 or 10 or 13 or 32) p++;
    }

    private NoeudJson Analyser(ref int p, NoeudJson? parent, string? cle, int indice)
    {
        Espaces(ref p);
        if (p >= Octets.Length) throw new FormatException("Document JSON incomplet.");
        int debut = p;
        byte c = Octets[p];
        if (c is (byte)'{' or (byte)'[')
        {
            bool objet = c == '{';
            var n = new NoeudJson { Genre = objet ? GenreJson.Objet : GenreJson.Tableau, Debut = debut, Parent = parent, Cle = cle, Indice = indice, Enfants = [] };
            byte fin = objet ? (byte)'}' : (byte)']';
            p++;
            Espaces(ref p);
            int i = 0;
            while (Octets[p] != fin)
            {
                string? k = null;
                if (objet)
                {
                    int dk = p;
                    FinTexte(ref p);
                    k = JsonSerializer.Deserialize<string>(Octets.AsSpan(dk, p - dk));
                    Espaces(ref p);
                    if (Octets[p] != ':') throw new FormatException("« : » attendu.");
                    p++;
                }
                n.Enfants.Add(Analyser(ref p, n, k, i++));
                Espaces(ref p);
                if (Octets[p] == ',') { p++; Espaces(ref p); }
                else if (Octets[p] != fin) throw new FormatException("Séparateur JSON attendu.");
            }
            p++;
            n.Fin = p;
            return n;
        }
        if (c == '"')
        {
            FinTexte(ref p);
            return new NoeudJson { Genre = GenreJson.Texte, Debut = debut, Fin = p, Parent = parent, Cle = cle, Indice = indice };
        }
        while (p < Octets.Length && Octets[p] is not (9 or 10 or 13 or 32 or (byte)',' or (byte)']' or (byte)'}')) p++;
        var genre = Encoding.ASCII.GetString(Octets, debut, p - debut) switch
        {
            "true" => GenreJson.Vrai,
            "false" => GenreJson.Faux,
            "null" => GenreJson.Nul,
            _ => GenreJson.Nombre
        };
        return new NoeudJson { Genre = genre, Debut = debut, Fin = p, Parent = parent, Cle = cle, Indice = indice };
    }

    private void FinTexte(ref int p)
    {
        p++;
        while (p < Octets.Length)
        {
            byte c = Octets[p++];
            if (c == '\\') p++;
            else if (c == '"') return;
        }
        throw new FormatException("Texte JSON non terminé.");
    }
}
