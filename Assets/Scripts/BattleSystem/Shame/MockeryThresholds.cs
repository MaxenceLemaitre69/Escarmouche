// ============================================================
//  MockeryThresholds.cs
//  Projet      : Escarmouche
//  Description : Source unique des seuils de honte. Répond à
//                « qu'est-ce qui est honteux ? », indépendamment
//                de la voix qui le commentera.
//                1 seul asset partagé par tout le système.
//  Dépendances : ShameStat.cs
// ============================================================

using UnityEngine;

namespace Escarmouche.Mockery
{
    [CreateAssetMenu(
        fileName = "MockeryThresholds",
        menuName = "Escarmouche/Mockery/Thresholds",
        order = 0)]
    public class MockeryThresholds : ScriptableObject
    {
        #region Seuils (éditables — valeurs de départ à équilibrer)

        [Header("Précision")]
        [Tooltip("Honteux si la précision est STRICTEMENT INFÉRIEURE à cette valeur (0–1). 0.35 = 35 %.")]
        [Range(0f, 1f)]
        [SerializeField] private float accuracyShameBelow = 0.35f;

        [Header("Headshots")]
        [Tooltip("Honteux si le nombre de headshots est INFÉRIEUR OU ÉGAL à cette valeur.")]
        [SerializeField] private int headshotsShameAtOrBelow = 0;

        [Header("Dégâts (sur le match)")]
        [Tooltip("Honteux si les dégâts totaux sont STRICTEMENT INFÉRIEURS à cette valeur.")]
        [SerializeField] private int damageShameBelow = 150;

        [Header("Kills (sur le match)")]
        [Tooltip("Honteux si les éliminations sont STRICTEMENT INFÉRIEURES à cette valeur.")]
        [SerializeField] private int killsShameBelow = 2;

        #endregion

        #region API de lecture

        /// <summary>
        /// Retourne true si la statistique fournie franchit son seuil de honte.
        /// </summary>
        public bool IsShameful(ShameStat stat, float accuracy01, int headshots, int damage, int kills)
        {
            switch (stat)
            {
                case ShameStat.Accuracy:  return accuracy01 < accuracyShameBelow;
                case ShameStat.Headshots: return headshots  <= headshotsShameAtOrBelow;
                case ShameStat.Damage:    return damage     < damageShameBelow;
                case ShameStat.Kills:     return kills      < killsShameBelow;
                default:                  return false;
            }
        }

        #endregion
    }
}