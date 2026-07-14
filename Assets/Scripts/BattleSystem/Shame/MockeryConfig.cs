// ============================================================
//  MockeryConfig.cs
//  Projet      : Escarmouche
//  Description : Agrège les données du système de moquerie
//                (seuils + 3 voix + ordre de priorité des stats).
//                Source unique de configuration passée au
//                générateur. 1 seul asset.
//  Dépendances : MockeryThresholds.cs, MockeryVoice.cs, ShameStat.cs
// ============================================================

using UnityEngine;

namespace Escarmouche.Mockery
{
    [CreateAssetMenu(
        fileName = "MockeryConfig",
        menuName = "Escarmouche/Mockery/Config",
        order = 2)]
    public class MockeryConfig : ScriptableObject
    {
        #region Références

        [Header("Seuils de honte (source unique)")]
        [SerializeField] private MockeryThresholds thresholds;

        [Header("Voix par palier de honte (rounds du perdant)")]
        [Tooltip("Perdant à 3 — défaite serrée (4–3). Voix la plus douce.")]
        [SerializeField] private MockeryVoice voiceCloseDefeat;   // Arbitre

        [Tooltip("Perdant à 1 ou 2 — défaite nette (4–1 / 4–2).")]
        [SerializeField] private MockeryVoice voiceClearDefeat;   // Commentateur

        [Tooltip("Perdant à 0 — humiliation totale (4–0). Voix la plus dure.")]
        [SerializeField] private MockeryVoice voiceTotalDefeat;   // Ami Cruel

        [Header("Priorité des stats honteuses (haut = plus humiliant)")]
        [Tooltip("La première stat honteuse dans cet ordre fournit la vanne.")]
        [SerializeField] private ShameStat[] shameStatPriority =
        {
            ShameStat.Kills, ShameStat.Damage, ShameStat.Accuracy, ShameStat.Headshots
        };

        #endregion

        #region API

        public MockeryThresholds Thresholds       => thresholds;
        public ShameStat[]       ShameStatPriority => shameStatPriority;

        /// <summary>
        /// Voix correspondant au nombre de rounds remportés par le perdant (format Bo7).
        /// </summary>
        public MockeryVoice GetVoiceForLoserRounds(int loserRounds)
        {
            if (loserRounds <= 0) return voiceTotalDefeat;   // 0
            if (loserRounds >= 3) return voiceCloseDefeat;   // 3
            return voiceClearDefeat;                          // 1 ou 2
        }

        #endregion
    }
}