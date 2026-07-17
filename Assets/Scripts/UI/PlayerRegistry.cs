// ============================================================
//  PlayerRegistry.cs
//  Projet      : Escarmouche
//  Description : Registre des joueurs actifs. Permet au
//                GameManager de retrouver les joueurs spawnés
//                dans une AUTRE scène (le lobby).
//                1 seul asset.
//  ⚠ Un ScriptableObject garde son état entre les runs en
//     éditeur → toujours appeler Clear() au démarrage du lobby.
//  Dépendances : PlayerCombatant.cs
// ============================================================

using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "PlayerRegistry",
    menuName = "Escarmouche/Player Registry",
    order = 0)]
public class PlayerRegistry : ScriptableObject
{
    // Non sérialisé : purement runtime.
    private readonly List<PlayerCombatant> _players = new List<PlayerCombatant>();

    public IReadOnlyList<PlayerCombatant> Players => _players;

    public PlayerCombatant One => _players.Count > 0 ? _players[0] : null;
    public PlayerCombatant Two => _players.Count > 1 ? _players[1] : null;

    public bool IsReady
    {
        get
        {
            PruneDestroyed();
            return _players.Count >= 2;
        }
    }

    public void Register(PlayerCombatant player)
    {
        if (player == null || _players.Contains(player)) return;
        _players.Add(player);
    }

    public void Unregister(PlayerCombatant player)
    {
        _players.Remove(player);
    }

    /// <summary>Vide le registre. À appeler au démarrage du lobby.</summary>
    public void Clear()
    {
        _players.Clear();
    }

    /// <summary>Retire les références vers des objets détruits.</summary>
    public void PruneDestroyed()
    {
        _players.RemoveAll(p => p == null);
    }
}