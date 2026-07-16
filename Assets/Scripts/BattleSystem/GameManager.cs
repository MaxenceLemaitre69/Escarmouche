// ============================================================
//  GameManager.cs
//  Projet      : Unity Escarmouche
//  Description : Boucle de match 1v1 split-screen.
//                Machine à états : PreMatch → RoundActive →
//                RoundEnd → (MatchEnd). Score, respawn,
//                sélection Nerve/Steady. Bo7 (premier à 4).
//                Les joueurs sont spawnés au runtime : le
//                match démarre quand les DEUX ont rejoint.
//  Dépendances : PlayerCombatant.cs, Health.cs,
//                PlayerSpawnHandler.cs
// ============================================================

using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public enum MatchState { PreMatch, RoundActive, RoundEnd, MatchEnd }

    [Header("Source des joueurs")]
    [Tooltip("Fournit les joueurs spawnés au runtime.")]
    [SerializeField] private PlayerSpawnHandler spawnHandler;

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

    // ── Joueurs (fournis au runtime, plus par l'Inspector) ───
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
    private void OnEnable()
    {
        if (spawnHandler != null)
            spawnHandler.OnBothPlayersReady += HandleBothPlayersReady;
    }

    private void OnDisable()
    {
        if (spawnHandler != null)
            spawnHandler.OnBothPlayersReady -= HandleBothPlayersReady;

        UnsubscribeHealth();
    }

    private void Start()
    {
        if (spawnHandler == null)
            Debug.LogError("[GameManager] PlayerSpawnHandler non assigné !");

        if (spawnOne == null || spawnTwo == null)
            Debug.LogError("[GameManager] Spawns non assignés !");

        // Le match ne démarre PAS ici : on attend les deux joueurs.
        SetState(MatchState.PreMatch);
    }

    private void Update()
    {
        if (_state != MatchState.RoundActive || !useRoundTimer) return;

        _roundTimer -= Time.deltaTime;
        if (_roundTimer <= 0f)
            ResolveTimeout();
    }

    // ════════════════════════════════════════════════════════
    //  ARRIVÉE DES JOUEURS
    // ════════════════════════════════════════════════════════
    private void HandleBothPlayersReady(PlayerCombatant one, PlayerCombatant two)
    {
        _playerOne = one;
        _playerTwo = two;

        SubscribeHealth();
        OnPlayersRegistered?.Invoke(_playerOne, _playerTwo);

        StartMatch();
    }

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
        if (_playerOne == null || _playerTwo == null || spawnOne == null || spawnTwo == null)
        {
            Debug.LogError("[GameManager] Impossible de démarrer : joueurs ou spawns manquants.");
            return;
        }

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