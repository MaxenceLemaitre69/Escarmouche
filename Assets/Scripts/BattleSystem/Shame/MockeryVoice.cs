// ============================================================
//  MockeryVoice.cs
//  Projet      : Escarmouche
//  Description : Une voix de moquerie (Arbitre / Commentateur /
//                Ami Cruel). Porte les titres, les vannes par
//                statistique et les vannes génériques de score.
//                Répond à « comment on s'en moque ? ».
//                1 asset par voix (3 au total).
//  Dépendances : ShameStat.cs
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Escarmouche.Mockery
{
    [CreateAssetMenu(
        fileName = "MockeryVoice",
        menuName = "Escarmouche/Mockery/Voice",
        order = 1)]
    public class MockeryVoice : ScriptableObject
    {
        #region Types

        /// <summary>
        /// Regroupe les vannes associées à une statistique honteuse.
        /// </summary>
        [Serializable]
        public class StatTauntGroup
        {
            public ShameStat stat;

            [Tooltip("Vannes possibles pour cette stat. Jetons acceptés : " +
                     "{accuracy} {headshots} {damage} {kills} {score}")]
            [TextArea(2, 4)]
            public List<string> taunts = new List<string>();
        }

        #endregion

        #region Identité

        [Header("Identité")]
        [Tooltip("Nom lisible de la voix (debug / éditeur).")]
        [SerializeField] private string voiceName = "Voix";

        #endregion

        #region Contenu

        [Header("Titres (grade ironique — indépendant des stats)")]
        [SerializeField] private List<string> titles = new List<string>();

        [Header("Vannes par statistique honteuse")]
        [SerializeField] private List<StatTauntGroup> statTaunts = new List<StatTauntGroup>();

        [Header("Vannes génériques (aucune stat honteuse — score seul)")]
        [TextArea(2, 4)]
        [SerializeField] private List<string> genericTaunts = new List<string>();

        #endregion

        #region API de lecture

        public string VoiceName => voiceName;

        /// <summary>Un titre au hasard, ou chaîne vide si la liste est vide.</summary>
        public string GetRandomTitle() => PickRandom(titles);

        /// <summary>
        /// Une vanne au hasard pour la stat donnée.
        /// Retourne null si aucune vanne n'existe pour cette stat.
        /// </summary>
        public string GetRandomTauntFor(ShameStat stat)
        {
            for (int i = 0; i < statTaunts.Count; i++)
            {
                if (statTaunts[i].stat == stat)
                    return PickRandom(statTaunts[i].taunts);
            }
            return null;
        }

        /// <summary>Une vanne générique au hasard, ou chaîne vide si vide.</summary>
        public string GetRandomGenericTaunt() => PickRandom(genericTaunts);

        #endregion

        #region Utilitaires

        private static string PickRandom(List<string> list)
        {
            if (list == null || list.Count == 0) return string.Empty;
            return list[UnityEngine.Random.Range(0, list.Count)];
        }

        #endregion

#if UNITY_EDITOR
        #region Remplissage éditeur (exclu du build)

        /// <summary>
        /// Remplit la voix depuis du contenu. Réservé aux scripts d'éditeur.
        /// N'existe pas dans le build final (#if UNITY_EDITOR).
        /// </summary>
        public void EditorPopulate(
            string name,
            List<string> newTitles,
            List<StatTauntGroup> newStatTaunts,
            List<string> newGenericTaunts)
        {
            voiceName     = name;
            titles        = newTitles;
            statTaunts    = newStatTaunts;
            genericTaunts = newGenericTaunts;
        }

        #endregion
#endif
    }
}