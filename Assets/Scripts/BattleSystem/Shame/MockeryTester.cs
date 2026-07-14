// ============================================================
//  MockeryTester.cs
//  Projet      : Escarmouche
//  Description : Outil de test du système de moquerie.
//                Force les 3 voix + le fallback avec des stats
//                réalistes, sans jouer de partie.
//                Clic droit sur le composant → menu contextuel.
//  ⚠ Outil de développement — à retirer avant la sortie.
//  Dépendances : MockeryConfig.cs, MockeryGenerator.cs
// ============================================================

using UnityEngine;
using Escarmouche.Mockery;

public class MockeryTester : MonoBehaviour
{
    [Header("Config à tester")]
    [SerializeField] private MockeryConfig mockeryConfig;

    [Header("Affichage optionnel (laisser vide pour Console seule)")]
    [Tooltip("Si assignés, les résultats s'affichent aussi dans ces textes.")]
    [SerializeField] private TMPro.TMP_Text titleTarget;
    [SerializeField] private TMPro.TMP_Text commentaryTarget;

    // ── Scénarios prédéfinis ─────────────────────────────────

    [ContextMenu("Test 1 — Ami Cruel (4-0, nul partout)")]
    private void TestAmiCruel()
    {
        // Perdant à 0, stats catastrophiques → vanne de stat, ton cruel.
        RunTest("AMI CRUEL (4-0)", winner: 4, loser: 0,
            accuracy01: 0.18f, headshots: 0, damage: 74, kills: 0);
    }

    [ContextMenu("Test 2 — Commentateur (4-1, mauvaises stats)")]
    private void TestCommentateur()
    {
        // Perdant à 1, stats faibles → vanne de stat, ton blasé.
        RunTest("COMMENTATEUR (4-1)", winner: 4, loser: 1,
            accuracy01: 0.29f, headshots: 0, damage: 132, kills: 1);
    }

    [ContextMenu("Test 3 — Arbitre (4-3, stats faibles)")]
    private void TestArbitreStats()
    {
        // Perdant à 3, mais une stat sous le seuil → vanne de stat, ton froid.
        RunTest("ARBITRE (4-3, stat honteuse)", winner: 4, loser: 3,
            accuracy01: 0.31f, headshots: 0, damage: 210, kills: 3);
    }

    [ContextMenu("Test 4 — Fallback générique (4-3, BIEN joué)")]
    private void TestFallback()
    {
        // Perdant à 3 avec de BONNES stats → aucune stat honteuse
        // → doit tomber sur la vanne GÉNÉRIQUE de score.
        RunTest("FALLBACK (4-3, bien joué)", winner: 4, loser: 3,
            accuracy01: 0.62f, headshots: 5, damage: 480, kills: 3);
    }

    [ContextMenu("▶ TOUT tester")]
    private void TestAll()
    {
        TestAmiCruel();
        TestCommentateur();
        TestArbitreStats();
        TestFallback();
    }

    // ── Exécution ────────────────────────────────────────────
    private void RunTest(string label, int winner, int loser,
                         float accuracy01, int headshots, int damage, int kills)
    {
        if (mockeryConfig == null)
        {
            Debug.LogError("[MockeryTester] MockeryConfig non assigné !");
            return;
        }

        MockeryInput input = new MockeryInput(winner, loser, accuracy01, headshots, damage, kills);
        MockeryResult result = MockeryGenerator.Generate(mockeryConfig, in input);

        if (!result.isValid)
        {
            Debug.LogWarning($"[MockeryTester] {label} → résultat INVALIDE (voix manquante ?)");
            return;
        }

        Debug.Log(
            $"<b>[{label}]</b>\n" +
            $"Voix   : {result.voiceName}\n" +
            $"Titre  : {result.title}\n" +
            $"Vanne  : {result.commentary}");

        if (titleTarget != null)      titleTarget.text      = result.title;
        if (commentaryTarget != null) commentaryTarget.text = result.commentary;
    }
}