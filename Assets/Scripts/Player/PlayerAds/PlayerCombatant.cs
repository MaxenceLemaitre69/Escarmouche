// ============================================================
//  PlayerCombatant.cs
//  Projet      : Unity Escarmouche
//  Description : Identité d'un joueur (id) + reset de round propre
//                (téléport CC-safe, PV, arme). Point d'ancrage
//                futur pour la moquerie et l'IA coop.
//                Force Health à ne jamais se détruire à la mort.
//  Dépendances : Health.cs, WeaponShoot.cs, CharacterController
// ============================================================

using UnityEngine;

[RequireComponent(typeof(Health))]
public class PlayerCombatant : MonoBehaviour
{
    [Header("Identité")]
    [SerializeField] private int playerId = 1;   // 1 ou 2 — écrasé au runtime si spawné

    [Header("Références (auto-remplies si vides)")]
    [SerializeField] private Health              health;
    [SerializeField] private WeaponShoot         weapon;
    [SerializeField] private CharacterController controller;

    public int    Id     => playerId;
    public Health Health => health;

    private void Awake()
    {
        if (health == null)     health     = GetComponent<Health>();
        if (weapon == null)     weapon     = GetComponentInChildren<WeaponShoot>();
        if (controller == null) controller = GetComponent<CharacterController>();

        if (health == null)
        {
            Debug.LogError($"[PlayerCombatant] ({gameObject.name}) Health manquant !");
            return;
        }

        // Un combattant se respawn, il ne se détruit JAMAIS à la mort.
        // On le force ici pour ne pas dépendre d'une case cochée à la main.
        health.SetDestroyOnDeath(false);
    }

    /// <summary>
    /// Attribue l'identifiant du joueur. Appelé au spawn par le
    /// PlayerSpawnHandler (les joueurs spawnés partagent le même prefab).
    /// </summary>
    public void SetPlayerId(int id)
    {
        playerId = id;
    }

    /// <summary>
    /// Remet le joueur en état de départ de round : position, PV, arme.
    /// </summary>
    public void ResetForNewRound(Vector3 position, Quaternion rotation)
    {
        // Un CharacterController actif écrase les writes de transform dans
        // le même frame → on le désactive le temps du repositionnement.
        bool hadController = controller != null && controller.enabled;
        if (hadController) controller.enabled = false;

        transform.SetPositionAndRotation(position, rotation);

        if (hadController) controller.enabled = true;

        health?.ResetHealth();
        weapon?.ResetWeaponState();
    }

    public void SetGameMode(bool steadyMode)
    {
        if (weapon != null) weapon.SetGameMode(steadyMode);
    }
}