// ============================================================
//  MockeryGenerator.cs
//  Projet      : Escarmouche
//  Description : Cerveau du système de moquerie. Classe pure
//                (non MonoBehaviour, testable). Choisit la voix
//                selon le score, la vanne selon la pire stat
//                honteuse, remplace les jetons dynamiques.
//  Dépendances : MockeryConfig.cs, MockeryVoice.cs,
//                MockeryThresholds.cs, ShameStat.cs
// ============================================================

using UnityEngine;

namespace Escarmouche.Mockery
{
    #region Types d'échange

    /// <summary>Données du match nécessaires à la moquerie (perdant).</summary>
    public readonly struct MockeryInput
    {
        public readonly int   winnerScore;
        public readonly int   loserScore;
        public readonly float accuracy01;   // 0–1
        public readonly int   headshots;
        public readonly int   damage;
        public readonly int   kills;

        public MockeryInput(int winnerScore, int loserScore,
                            float accuracy01, int headshots, int damage, int kills)
        {
            this.winnerScore = winnerScore;
            this.loserScore  = loserScore;
            this.accuracy01  = accuracy01;
            this.headshots   = headshots;
            this.damage      = damage;
            this.kills       = kills;
        }
    }

    /// <summary>Résultat prêt à afficher pour le perdant.</summary>
    public readonly struct MockeryResult
    {
        public readonly string title;
        public readonly string commentary;
        public readonly string voiceName;   // debug
        public readonly bool   isValid;

        public MockeryResult(string title, string commentary, string voiceName, bool isValid)
        {
            this.title      = title;
            this.commentary = commentary;
            this.voiceName  = voiceName;
            this.isValid    = isValid;
        }

        public static MockeryResult Invalid =>
            new MockeryResult(string.Empty, string.Empty, string.Empty, false);
    }

    #endregion

    public static class MockeryGenerator
    {
        /// <summary>
        /// Génère la moquerie du perdant à partir de la config et des données du match.
        /// </summary>
        public static MockeryResult Generate(MockeryConfig config, in MockeryInput input)
        {
            if (config == null)
            {
                Debug.LogWarning("[MockeryGenerator] MockeryConfig null.");
                return MockeryResult.Invalid;
            }

            MockeryVoice voice = config.GetVoiceForLoserRounds(input.loserScore);
            if (voice == null)
            {
                Debug.LogWarning($"[MockeryGenerator] Aucune voix pour un perdant à {input.loserScore} round(s).");
                return MockeryResult.Invalid;
            }

            string rawCommentary = SelectCommentary(config, voice, in input);
            string rawTitle      = voice.GetRandomTitle();

            string title      = ReplaceTokens(rawTitle, in input);
            string commentary = ReplaceTokens(rawCommentary, in input);

            return new MockeryResult(title, commentary, voice.VoiceName, true);
        }

        // ── Sélection de la vanne ────────────────────────────
        private static string SelectCommentary(MockeryConfig config, MockeryVoice voice, in MockeryInput input)
        {
            MockeryThresholds t = config.Thresholds;

            if (t != null && config.ShameStatPriority != null)
            {
                // Première stat honteuse dans l'ordre de priorité.
                foreach (ShameStat stat in config.ShameStatPriority)
                {
                    if (t.IsShameful(stat, input.accuracy01, input.headshots, input.damage, input.kills))
                    {
                        string taunt = voice.GetRandomTauntFor(stat);
                        if (!string.IsNullOrEmpty(taunt))
                            return taunt;
                    }
                }
            }

            // Aucune stat honteuse → vanne générique de score.
            return voice.GetRandomGenericTaunt();
        }

        // ── Remplacement des jetons ──────────────────────────
        private static string ReplaceTokens(string s, in MockeryInput input)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;

            int accuracyPercent = Mathf.RoundToInt(Mathf.Clamp01(input.accuracy01) * 100f);
            string score = $"{input.winnerScore}\u2013{input.loserScore}"; // 4–3 (en-dash)

            return s
                .Replace("{accuracy}",  accuracyPercent.ToString())
                .Replace("{headshots}", input.headshots.ToString())
                .Replace("{damage}",    input.damage.ToString())
                .Replace("{kills}",     input.kills.ToString())
                .Replace("{score}",     score);
        }
    }
}