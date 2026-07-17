// ============================================================
//  PlayerSpawnHandler.cs
//  Projet      : Escarmouche
//  Description : Écoute les spawns du PlayerInputManager.
//                Attribue le playerId, inscrit au registre,
//                rend les joueurs persistants entre scènes,
//                découpe l'écran en split horizontal et gère
//                l'Audio Listener unique.
//  ⚠ À POSER sur le même GameObject que le PlayerInputManager,
//     dans la scène LOBBY.
//  ⚠ Enable Split-Screen doit être DÉCOCHÉ sur le manager.
//  ⚠ Notification Behavior du manager = Invoke C Sharp Events.
//  Dépendances : PlayerCombatant.cs, PlayerRegistry.cs
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(PlayerInputManager))]
public class PlayerSpawnHandler : MonoBehaviour
{
    [Header("Registre (traverse les scènes)")]
    [SerializeField] private PlayerRegistry registry;

    [Header("Scènes")]
    [Tooltip("Nom exact de la scène de jeu. Les caméras joueurs y sont rallumées.")]
    [SerializeField] private string gameSceneName = "SceneAimTest";

    [Header("Split-screen")]
    [Tooltip("Découpe l'écran : J1 en haut, J2 en bas.")]
    [SerializeField] private bool horizontalSplit = true;
    [Tooltip("FOV vertical des caméras en split (les vues sont larges et courtes).")]
    [SerializeField] private float splitFieldOfView = 75f;

    [Header("Options")]
    [Tooltip("Un seul Audio Listener peut être actif : celui du joueur 1.")]
    [SerializeField] private bool singleAudioListener = true;

    // ── Registre local ───────────────────────────────────────
    private readonly List<PlayerCombatant> _combatants = new List<PlayerCombatant>();
    private readonly List<Camera>          _cameras    = new List<Camera>();

    /// <summary>Émis quand les DEUX joueurs sont prêts. (J1, J2)</summary>
    public event Action<PlayerCombatant, PlayerCombatant> OnBothPlayersReady;

    /// <summary>Émis à chaque arrivée. (playerId)</summary>
    public event Action<int> OnPlayerJoined;

    public IReadOnlyList<PlayerCombatant> Combatants => _combatants;
    public bool BothReady => _combatants.Count >= 2;

    private PlayerInputManager _manager;

    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        _manager = GetComponent<PlayerInputManager>();

        // Ce manager survit au chargement de la scène de jeu.
        DontDestroyOnLoad(gameObject);

        // Un SO garde son état entre les runs en éditeur : on repart propre.
        if (registry != null) registry.Clear();
        else Debug.LogError("[PlayerSpawnHandler] PlayerRegistry non assigné !");
    }

    private void OnEnable()
    {
        if (_manager != null)
        {
            _manager.onPlayerJoined += HandlePlayerJoined;
            _manager.onPlayerLeft   += HandlePlayerLeft;
        }
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        if (_manager != null)
        {
            _manager.onPlayerJoined -= HandlePlayerJoined;
            _manager.onPlayerLeft   -= HandlePlayerLeft;
        }
        SceneManager.sceneLoaded -= HandleSceneLoaded;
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
        registry?.Register(combatant);

        // Le joueur doit survivre au passage Lobby → Game.
        DontDestroyOnLoad(combatant.gameObject);

        // Retient la caméra pour le découpage d'écran.
        if (input.camera != null) _cameras.Add(input.camera);
        else Debug.LogWarning($"[PlayerSpawnHandler] Joueur {id} : PlayerInput.camera non assignée.");

        // Un seul Audio Listener actif (sinon Unity râle).
        if (singleAudioListener)
        {
            AudioListener listener = combatant.GetComponentInChildren<AudioListener>(true);
            if (listener != null) listener.enabled = (id == 1);
        }

        // Au lobby, le joueur ne doit rien afficher : on coupe sa caméra.
        // Le PlayerCanvas étant en Screen Space - Camera, le HUD s'éteint avec.
        SetPlayerCamerasActive(IsInGameScene());

        ApplyViewports();

        Debug.Log($"[PlayerSpawnHandler] Joueur {id} rejoint ({input.currentControlScheme}).");

        OnPlayerJoined?.Invoke(id);

        if (_combatants.Count == 2)
            OnBothPlayersReady?.Invoke(_combatants[0], _combatants[1]);
    }

    private void HandlePlayerLeft(PlayerInput input)
    {
        PlayerCombatant combatant = input.GetComponent<PlayerCombatant>();
        if (combatant != null)
        {
            _combatants.Remove(combatant);
            registry?.Unregister(combatant);
        }

        if (input.camera != null) _cameras.Remove(input.camera);

        ApplyViewports();
    }

    // ════════════════════════════════════════════════════════
    //  CHANGEMENT DE SCÈNE
    // ════════════════════════════════════════════════════════
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // En arrivant dans le jeu, on rallume les caméras joueurs
        // et on réapplique les viewports (la scène a pu les perturber).
        bool inGame = scene.name == gameSceneName;
        SetPlayerCamerasActive(inGame);
        if (inGame) ApplyViewports();
    }

    private bool IsInGameScene()
    {
        return SceneManager.GetActiveScene().name == gameSceneName;
    }

    private void SetPlayerCamerasActive(bool active)
    {
        for (int i = 0; i < _cameras.Count; i++)
            if (_cameras[i] != null) _cameras[i].enabled = active;
    }

    // ════════════════════════════════════════════════════════
    //  SPLIT-SCREEN
    //  Un seul joueur → plein écran. Deux → J1 haut, J2 bas.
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