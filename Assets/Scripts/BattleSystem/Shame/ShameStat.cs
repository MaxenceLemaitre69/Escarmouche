// ============================================================
//  ShameStat.cs
//  Projet      : Escarmouche
//  Description : Énumère les statistiques susceptibles de
//                déclencher une vanne. Clé de liaison entre
//                MockeryThresholds, MockeryVoice et le générateur.
//  Dépendances : Aucune
// ============================================================

namespace Escarmouche.Mockery
{
    public enum ShameStat
    {
        Accuracy,   // précision (%)
        Headshots,  // nombre de headshots
        Damage,     // dégâts infligés sur le match
        Kills       // éliminations sur le match
    }
}