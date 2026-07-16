// ============================================================
//  PlayerSpawnHandler.cs
//  Projet      : Unity Escarmouche
//  Description : Écoute les spawns du PlayerInputManager.
//                Attribue le playerId, place le joueur sur son
//                spawn, découpe l'écran en split horizontal,
//                gère l'Audio Listener unique et tient le
//                registre des combattants pour le GameManager.
//  ⚠ À POSER sur le même GameObject que le PlayerInputManager.
//  ⚠ Enable Split-Screen doit être DÉCOCHÉ sur le manager :
//     on gère les viewports ici pour obtenir du haut/bas.
//  Dépendances : PlayerCombatant.cs, PlayerInputManager
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInputManager))]
public class PlayerSpawnHandler : MonoBehaviour
{
    [Header("Spawns")]
    [SerializeField] private Transform spawnOne;
    [SerializeField] private Transform spawnTwo;

    [Header("Split-screen")]
    [Tooltip("Découpe l'écran : J1 en haut, J2 en bas.")]
    [SerializeField] private bool horizontalSplit = true;
    [Tooltip("FOV vertical des caméras en split (les vues sont larges et courtes).")]
    [SerializeField] private float splitFieldOfView = 75f;

    [Header("Options")]
    [Tooltip("Un seul Audio Listener peut être actif : celui du joueur 1.")]
    [SerializeField] private bool singleAudioListener = true;

    // ── Registre des joueurs ─────────────────────────────────
    private readonly List<PlayerCombatant> _combatants = new List<PlayerCombatant>();

    /// <summary>Émis quand les DEUX joueurs sont prêts. (J1, J2)</summary>
    public event Action<PlayerCombatant, PlayerCombatant> OnBothPlayersReady;

    public IReadOnlyList<PlayerCombatant> Combatants => _combatants;
    public bool BothReady => _combatants.Count >= 2;

    private PlayerInputManager _manager;

    // Caméras retenues pour recalculer les viewports à chaque arrivée.
    private readonly List<Camera> _cameras = new List<Camera>();

    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        _manager = GetComponent<PlayerInputManager>();
    }

    private void OnEnable()
    {
        if (_manager != null)
        {
            _manager.onPlayerJoined += HandlePlayerJoined;
            _manager.onPlayerLeft   += HandlePlayerLeft;
        }
    }

    private void OnDisable()
    {
        if (_manager != null)
        {
            _manager.onPlayerJoined -= HandlePlayerJoined;
            _manager.onPlayerLeft   -= HandlePlayerLeft;
        }
    }

    // ════════════════════════════════════════════════════════
    //  SPAWN
    // ════════════════════════════════════════════════════════
    private void HandlePlayerJoined(PlayerInput input)
    {
        PlayerCombatant combatant = input.GetComponent<PlayerCombatant>();
        if (combatant == null)
        {
            Debug.LogError("[PlayerSpawnHandler] Le prefab joueur n'a pas de PlayerCombatant !");
            return;
        }

        // L'ordre d'arrivée détermine l'identité : 1er = J1, 2e = J2.
        int id = _combatants.Count + 1;
        combatant.SetPlayerId(id);
        combatant.gameObject.name = $"Player_{id}";

        _combatants.Add(combatant);

        // Retient la caméra du joueur pour le découpage d'écran.
        if (input.camera != null) _cameras.Add(input.camera);
        else Debug.LogWarning($"[PlayerSpawnHandler] Joueur {id} : PlayerInput.camera non assignée.");

        // Place le joueur sur son spawn.
        Transform spawn = id == 1 ? spawnOne : spawnTwo;
        if (spawn != null)
            combatant.ResetForNewRound(spawn.position, spawn.rotation);
        else
            Debug.LogWarning($"[PlayerSpawnHandler] Spawn du joueur {id} non assigné.");

        // Un seul Audio Listener actif dans la scène (sinon Unity râle).
        if (singleAudioListener)
        {
            AudioListener listener = combatant.GetComponentInChildren<AudioListener>(true);
            if (listener != null) listener.enabled = (id == 1);
        }

        ApplyViewports();

        Debug.Log($"[PlayerSpawnHandler] Joueur {id} rejoint ({input.currentControlScheme}).");

        if (_combatants.Count == 2)
            OnBothPlayersReady?.Invoke(_combatants[0], _combatants[1]);
    }

    private void HandlePlayerLeft(PlayerInput input)
    {
        PlayerCombatant combatant = input.GetComponent<PlayerCombatant>();
        if (combatant != null) _combatants.Remove(combatant);

        if (input.camera != null) _cameras.Remove(input.camera);

        ApplyViewports();
    }

    // ════════════════════════════════════════════════════════
    //  SPLIT-SCREEN
    //  Un seul joueur  → plein écran.
    //  Deux joueurs    → J1 en haut, J2 en bas.
    // ════════════════════════════════════════════════════════
    private void ApplyViewports()
    {
        if (!horizontalSplit) return;

        for (int i = 0; i < _cameras.Count; i++)
        {
            Camera cam = _cameras[i];
            if (cam == null) continue;

            if (_cameras.Count <= 1)
            {
                cam.rect = new Rect(0f, 0f, 1f, 1f);          // plein écran
            }
            else
            {
                // i = 0 → moitié haute ; i = 1 → moitié basse.
                float y = (i == 0) ? 0.5f : 0f;
                cam.rect = new Rect(0f, y, 1f, 0.5f);
                cam.fieldOfView = splitFieldOfView;
            }
        }
    }
}