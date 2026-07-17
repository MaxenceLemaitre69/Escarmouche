// ============================================================
//  GameManager.cs
//  Projet      : Escarmouche
//  Description : Boucle de match 1v1 split-screen.
//                Machine à états : PreMatch → RoundActive →
//                RoundEnd → (MatchEnd). Score, respawn,
//                sélection Nerve/Steady. Bo7 (premier à 4).
//                Les joueurs sont spawnés dans le LOBBY et
//                retrouvés via le PlayerRegistry (SO).
//  Dépendances : PlayerCombatant.cs, Health.cs, PlayerRegistry.cs
// ============================================================

using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public enum MatchState { PreMatch, RoundActive, RoundEnd, MatchEnd }

    [Header("Source des joueurs")]
    [Tooltip("Registre rempli par le PlayerSpawnHandler dans le lobby.")]
    [SerializeField] private PlayerRegistry registry;

    [Header("Spawns")]
    [SerializeField] private Transform spawnOne;
    [SerializeField] private Transform spawnTwo;

    [Header("Règles")]
    [SerializeField] private int   roundsToWin     = 4;     // Bo7 → premier à 4
    [SerializeField] private bool  steadyMode      = false; // false = Nerve
    [SerializeField] private float roundStartDelay = 1.5f;
    [SerializeField] private float roundEndDelay   = 2.5f;

    [Header("Timer anti-blocage (désactivé par défaut)")]
    [SerializeField] private bool  useRoundTimer  = false;
    [SerializeField] private float roundTimeLimit = 60f;

    // ── Événements ───────────────────────────────────────────
    public System.Action<int, int>   OnScoreChanged;   // (scoreOne, scoreTwo)
    public System.Action<int>        OnRoundWon;       // playerId
    public System.Action<int>        OnMatchWon;       // playerId
    public System.Action<MatchState> OnStateChanged;

    /// <summary>Émis quand les deux joueurs sont connus. (J1, J2)</summary>
    public System.Action<PlayerCombatant, PlayerCombatant> OnPlayersRegistered;

    // ── Joueurs (issus du registre) ──────────────────────────
    private PlayerCombatant _playerOne;
    private PlayerCombatant _playerTwo;

    public PlayerCombatant PlayerOne => _playerOne;
    public PlayerCombatant PlayerTwo => _playerTwo;

    // ── État interne ─────────────────────────────────────────
    private int        _scoreOne;
    private int        _scoreTwo;
    private float      _roundTimer;
    private MatchState _state;

    public MatchState State    => _state;
    public int        ScoreOne => _scoreOne;
    public int        ScoreTwo => _scoreTwo;

    // ════════════════════════════════════════════════════════
    private void OnDisable()
    {
        UnsubscribeHealth();
    }

    private void Start()
    {
        SetState(MatchState.PreMatch);

        if (registry == null)
        {
            Debug.LogError("[GameManager] PlayerRegistry non assigné !");
            return;
        }
        if (spawnOne == null || spawnTwo == null)
        {
            Debug.LogError("[GameManager] Spawns non assignés !");
            return;
        }
        if (!registry.IsReady)
        {
            Debug.LogError("[GameManager] Le registre ne contient pas 2 joueurs. " +
                           "Lance le jeu depuis la scène Lobby.");
            return;
        }

        _playerOne = registry.One;
        _playerTwo = registry.Two;

        SubscribeHealth();
        OnPlayersRegistered?.Invoke(_playerOne, _playerTwo);

        StartMatch();
    }

    private void Update()
    {
        if (_state != MatchState.RoundActive || !useRoundTimer) return;

        _roundTimer -= Time.deltaTime;
        if (_roundTimer <= 0f)
            ResolveTimeout();
    }

    // ════════════════════════════════════════════════════════
    //  ABONNEMENTS
    // ════════════════════════════════════════════════════════
    private void SubscribeHealth()
    {
        UnsubscribeHealth();   // sécurité anti-doublon

        if (_playerOne != null && _playerOne.Health != null) _playerOne.Health.OnDeath += HandleDeath;
        if (_playerTwo != null && _playerTwo.Health != null) _playerTwo.Health.OnDeath += HandleDeath;
    }

    private void UnsubscribeHealth()
    {
        if (_playerOne != null && _playerOne.Health != null) _playerOne.Health.OnDeath -= HandleDeath;
        if (_playerTwo != null && _playerTwo.Health != null) _playerTwo.Health.OnDeath -= HandleDeath;
    }

    // ════════════════════════════════════════════════════════
    //  CYCLE DE MATCH
    // ════════════════════════════════════════════════════════
    private void StartMatch()
    {
        _scoreOne = 0;
        _scoreTwo = 0;
        OnScoreChanged?.Invoke(_scoreOne, _scoreTwo);

        _playerOne.SetGameMode(steadyMode);
        _playerTwo.SetGameMode(steadyMode);

        SetState(MatchState.PreMatch);
        StartCoroutine(BeginRoundRoutine());
    }

    private IEnumerator BeginRoundRoutine()
    {
        _playerOne.ResetForNewRound(spawnOne.position, spawnOne.rotation);
        _playerTwo.ResetForNewRound(spawnTwo.position, spawnTwo.rotation);

        yield return new WaitForSeconds(roundStartDelay);

        _roundTimer = roundTimeLimit;
        SetState(MatchState.RoundActive);
    }

    // ════════════════════════════════════════════════════════
    //  RÉSOLUTION D'UNE MORT
    // ════════════════════════════════════════════════════════
    private void HandleDeath(Health victim, GameObject killer)
    {
        if (_state != MatchState.RoundActive) return; // ignore morts hors-combat

        PlayerCombatant scorer = ResolveScorer(victim, killer);
        if (scorer == null)
        {
            Debug.LogWarning("[GameManager] HandleDeath : aucun scorer résolu !");
            return;
        }

        AwardRound(scorer.Id);
    }

    private PlayerCombatant ResolveScorer(Health victim, GameObject killer)
    {
        // Cas normal : tueur identifié (et ce n'est pas un suicide)
        if (killer != null)
        {
            PlayerCombatant pc = killer.GetComponentInParent<PlayerCombatant>();
            if (pc != null && pc.Health != victim) return pc;
        }

        // Fallback 1v1 : pas de tueur valide → l'adversaire de la victime marque
        if (victim == _playerOne.Health) return _playerTwo;
        if (victim == _playerTwo.Health) return _playerOne;
        return null;
    }

    private void ResolveTimeout()
    {
        // Personne n'est mort dans le temps imparti.
        // v1 : round nul, on relance sans marquer.
        SetState(MatchState.RoundEnd);
        StartCoroutine(NextRoundAfterDelay());
    }

    private void AwardRound(int playerId)
    {
        if (playerId == 1) _scoreOne++;
        else               _scoreTwo++;

        OnScoreChanged?.Invoke(_scoreOne, _scoreTwo);
        OnRoundWon?.Invoke(playerId);
        SetState(MatchState.RoundEnd);

        if (_scoreOne >= roundsToWin || _scoreTwo >= roundsToWin)
        {
            int winner = _scoreOne >= roundsToWin ? 1 : 2;
            OnMatchWon?.Invoke(winner);
            SetState(MatchState.MatchEnd);
            return;
        }

        StartCoroutine(NextRoundAfterDelay());
    }

    private IEnumerator NextRoundAfterDelay()
    {
        yield return new WaitForSeconds(roundEndDelay);
        StartCoroutine(BeginRoundRoutine());
    }

    // ════════════════════════════════════════════════════════
    //  UTILITAIRES
    // ════════════════════════════════════════════════════════
    private void SetState(MatchState newState)
    {
        _state = newState;
        OnStateChanged?.Invoke(_state);
    }

    public void SetSteadyMode(bool steady)
    {
        steadyMode = steady;
        if (_playerOne != null) _playerOne.SetGameMode(steady);
        if (_playerTwo != null) _playerTwo.SetGameMode(steady);
    }
}