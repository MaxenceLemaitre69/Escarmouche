// ============================================================
//  MockeryContentGenerator.cs
//  Projet      : Escarmouche
//  EMPLACEMENT  : doit être dans un dossier nommé "Editor/"
//                 (sinon casse le build — API UnityEditor).
//  Description : Crée et pré-remplit les assets du système de
//                moquerie (1 Thresholds + 3 Voices) depuis les
//                banques du GDD 4.8. Menu Escarmouche/Mockery.
//  Dépendances : ShameStat.cs, MockeryThresholds.cs, MockeryVoice.cs
// ============================================================

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Escarmouche.Mockery;

public static class MockeryContentGenerator
{
    private const string FolderPath = "Assets/ScriptableObjects/Mockery";

    [MenuItem("Escarmouche/Mockery/Générer le contenu")]
    public static void Generate()
    {
        EnsureFolder();

        // 1 asset de seuils (valeurs par défaut du script — non écrasé s'il existe).
        CreateIfMissing<MockeryThresholds>($"{FolderPath}/MockeryThresholds.asset", null);

        // 3 voix.
        CreateOrUpdateVoice("Voice_Arbitre",       BuildArbitre());
        CreateOrUpdateVoice("Voice_Commentateur",  BuildCommentateur());
        CreateOrUpdateVoice("Voice_AmiCruel",      BuildAmiCruel());

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Mockery] Contenu généré dans " + FolderPath);
    }

    // ── Création dossier ────────────────────────────────────
    private static void EnsureFolder()
    {
        if (AssetDatabase.IsValidFolder(FolderPath)) return;

        // Crée l'arborescence niveau par niveau.
        string[] parts = FolderPath.Split('/');
        string current = parts[0]; // "Assets"
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    // ── Helpers de création ─────────────────────────────────
    private static T CreateIfMissing<T>(string path, System.Action<T> init) where T : ScriptableObject
    {
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null)
        {
            Debug.Log($"[Mockery] {Path.GetFileName(path)} existe déjà — conservé.");
            return existing;
        }

        T asset = ScriptableObject.CreateInstance<T>();
        init?.Invoke(asset);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static void CreateOrUpdateVoice(string fileName, VoiceContent c)
    {
        string path = $"{FolderPath}/{fileName}.asset";
        MockeryVoice voice = AssetDatabase.LoadAssetAtPath<MockeryVoice>(path);

        bool created = false;
        if (voice == null)
        {
            voice = ScriptableObject.CreateInstance<MockeryVoice>();
            created = true;
        }

        voice.EditorPopulate(c.name, c.titles, c.statTaunts, c.generics);

        if (created)
            AssetDatabase.CreateAsset(voice, path);
        else
            EditorUtility.SetDirty(voice);

        Debug.Log($"[Mockery] {fileName} {(created ? "créé" : "mis à jour")}.");
    }

    // ── Structure de contenu ────────────────────────────────
    private class VoiceContent
    {
        public string name;
        public List<string> titles;
        public List<MockeryVoice.StatTauntGroup> statTaunts;
        public List<string> generics;
    }

    private static MockeryVoice.StatTauntGroup Group(ShameStat stat, params string[] taunts)
        => new MockeryVoice.StatTauntGroup { stat = stat, taunts = new List<string>(taunts) };

    // ── Banques (GDD 4.8) ───────────────────────────────────
    private static VoiceContent BuildArbitre() => new VoiceContent
    {
        name = "Arbitre Bureaucratique",
        titles = new List<string>
        {
            "Dossier classé sans suite",
            "Affaire jugée sans intérêt",
            "Requête de victoire rejetée",
            "Formulaire de défaite dûment complété",
            "Numéro de dossier attribué : aucune suite prévue",
        },
        statTaunts = new List<MockeryVoice.StatTauntGroup>
        {
            Group(ShameStat.Accuracy,
                "Taux de réussite au tir : {accuracy} %. Consigné au registre. Aucune suite ne sera donnée.",
                "Précision relevée : {accuracy} %. Le service statistique décline toute responsabilité."),
            Group(ShameStat.Headshots,
                "Rubrique « tirs à la tête » : {headshots}. Case laissée vide. Conforme aux prévisions.",
                "Aucun headshot recensé. Le formulaire est accepté malgré l'absence de contenu."),
            Group(ShameStat.Damage,
                "Dégâts totaux infligés : {damage} points. Montant insuffisant pour ouvrir un dossier.",
                "Volume de dégâts : {damage}. Classé dans la catégorie « négligeable »."),
            Group(ShameStat.Kills,
                "Éliminations enregistrées : {kills}. Un agent vérifiera s'il s'agit d'une erreur de saisie.",
                "Nombre de victimes : {kills}. Le quota minimal n'est pas atteint."),
        },
        generics = new List<string>
        {
            "Défaite constatée au score de {score}. Aucun fait notable. Dossier clos.",
            "Résultat enregistré : {score}. Le dossier ne présente aucune particularité.",
        },
    };

    private static VoiceContent BuildCommentateur() => new VoiceContent
    {
        name = "Commentateur Désabusé",
        titles = new List<string>
        {
            "On a connu mieux",
            "Un match, disons, oubliable",
            "Bon... c'était quelque chose",
            "À revoir. Ou pas.",
            "Le genre de partie qu'on efface de la bande",
        },
        statTaunts = new List<MockeryVoice.StatTauntGroup>
        {
            Group(ShameStat.Accuracy,
                "{accuracy} % de précision. J'ai vu des tourelles débranchées viser mieux. Enfin bref.",
                "Et cette précision de {accuracy} %... on va dire que le décor a beaucoup souffert."),
            Group(ShameStat.Headshots,
                "{headshots} headshot. Zéro. Sur tout le match. Les casques adverses ont pris des vacances.",
                "Pas un seul tir à la tête. J'ai arrêté de compter à... ah non, y avait rien à compter."),
            Group(ShameStat.Damage,
                "{damage} points de dégâts au total. On a vu des courants d'air plus menaçants.",
                "{damage} de dégâts sur tout le match. J'ai connu des PNJ décoratifs plus impliqués."),
            Group(ShameStat.Kills,
                "{kills} élimination. Une. On va encadrer ça, c'est rare.",
                "{kills} kill au compteur. On applaudit l'effort. Poliment. De loin."),
        },
        generics = new List<string>
        {
            "Défaite {score}. Rien à sauver, rien à commenter. On passe au replay suivant.",
            "{score}. J'ai regardé, oui. J'aurais préféré que non.",
        },
    };

    private static VoiceContent BuildAmiCruel() => new VoiceContent
    {
        name = "Ami Cruel",
        titles = new List<string>
        {
            "On reste amis quand même",
            "Faut qu'on parle, toi et moi",
            "Je dis ça parce que je t'aime bien",
            "C'était courageux de ta part",
            "T'inquiète, ça arrive... souvent, apparemment",
        },
        statTaunts = new List<MockeryVoice.StatTauntGroup>
        {
            Group(ShameStat.Accuracy,
                "{accuracy} % de précision. Franchement, tu vises avec les yeux ou par principe ?",
                "{accuracy} %. J'ai envie de te prendre dans mes bras. Et de cacher la manette."),
            Group(ShameStat.Headshots,
                "Zéro headshot. Zéro. Je savais que t'étais gentil, mais à ce point c'est presque tendre.",
                "{headshots} tir à la tête. Tu les épargnes ? C'est mignon. Inquiétant, mais mignon."),
            Group(ShameStat.Damage,
                "{damage} points de dégâts. Sur tout le match. Mon grand, il faut qu'on ait une discussion.",
                "{damage} de dégâts. J'ai fait plus de mal à un mur en peinture. Sans le vouloir."),
            Group(ShameStat.Kills,
                "{kills} kill. Un. Et encore, je suis presque sûr qu'il s'est suicidé de pitié.",
                "{kills} élimination sur tout le match. Je vais devoir revoir pourquoi je joue avec toi."),
        },
        generics = new List<string>
        {
            "{score}. Zéro round. ZÉRO. On va devoir avoir une vraie conversation, toi et moi.",
            "Battu {score}. Je te charrie, mais... non en fait je te charrie vraiment. Zéro round.",
        },
    };
}