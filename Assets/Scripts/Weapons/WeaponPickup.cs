// ============================================================
//  WeaponPickup.cs
//  Projet      : Unity Escarmouche
//  Description : Ramassage d'arme avec la touche E
//                Swap ou ajout selon ce que le joueur porte
//  Dépendances : WeaponShoot.cs, New Input System
// ============================================================

using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponPickup : MonoBehaviour
{
    // ── Config ───────────────────────────────────────────────
    [Header("Arme de ce pickup")]
    [SerializeField] private GameObject weaponPrefab;
    [SerializeField] private string     weaponName = "Arme";

    [Header("Interaction")]
    [SerializeField] private float interactRange = 2.5f;
    [SerializeField] private LayerMask playerMask;

    // ── UI Prompt ────────────────────────────────────────────
    [Header("Prompt UI (optionnel)")]
    [SerializeField] private GameObject promptUI;   // ex: "[E] Ramasser"

    // ── État interne ─────────────────────────────────────────
    private Transform _playerInRange;

    // ════════════════════════════════════════════════════════
    private void Update()
    {
        DetectNearbyPlayer();
    }

    // ════════════════════════════════════════════════════════
    //  DÉTECTION
    // ════════════════════════════════════════════════════════
    private void DetectNearbyPlayer()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, interactRange, playerMask);

        if (hits.Length > 0)
        {
            _playerInRange = hits[0].transform;
            promptUI?.SetActive(true);
        }
        else
        {
            _playerInRange = null;
            promptUI?.SetActive(false);
        }
    }

    // ════════════════════════════════════════════════════════
    //  NEW INPUT SYSTEM — CALLBACK
    //  Note : ce callback est déclenché par le PlayerInput
    //  du joueur qui est dans le rayon de pickup
    // ════════════════════════════════════════════════════════

    /// <summary>
    /// Appelé par le PlayerInput du joueur sur l'Action "Interact".
    /// Le PlayerInput doit être sur le joueur, pas sur ce pickup.
    /// </summary>
    public void TryPickup(Transform player)
    {
        if (_playerInRange == null || _playerInRange != player) return;
        if (weaponPrefab == null) return;

        // Cherche le point d'attache de l'arme sur le joueur
        Transform weaponHolder = player.Find("WeaponHolder");
        if (weaponHolder == null)
        {
            Debug.LogWarning("[WeaponPickup] Aucun WeaponHolder trouvé sur le joueur.");
            return;
        }

        // Supprime l'arme actuelle si présente
        if (weaponHolder.childCount > 0)
            Destroy(weaponHolder.GetChild(0).gameObject);

        // Instancie la nouvelle arme
        Instantiate(weaponPrefab, weaponHolder.position, weaponHolder.rotation, weaponHolder);

        // Désactive le pickup
        promptUI?.SetActive(false);
        gameObject.SetActive(false);   // ou Destroy selon le design
    }

    // ════════════════════════════════════════════════════════
    //  GIZMOS
    // ════════════════════════════════════════════════════════
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRange);
    }
#endif
}