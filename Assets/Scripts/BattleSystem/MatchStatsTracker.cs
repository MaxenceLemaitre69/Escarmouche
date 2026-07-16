// ============================================================
//  MatchStatsTracker.cs
//  Projet      : Unity Escarmouche
//  Description : Collecte les stats réelles par round et en
//                cumul de match, pour les deux joueurs.
//                Matière première du système de moquerie.
//                Les joueurs étant spawnés au runtime, le
//                tracker se câble via GameManager.OnPlayersRegistered.
//  Dépendances : GameManager.cs, PlayerCombatant.cs, WeaponShoot.cs
// ============================================================

using System;
using UnityEngine;

public class MatchStatsTracker : MonoBehaviour
{
    // ── Bloc de stats d'un joueur ────────────────────────────
    [Serializable]
    public class PlayerStats
    {
        public int kills;
        public int headshots;
        public int shotsFired;
        public int shotsHit;
        public int damageDealt;

        public float Accuracy => shotsFired > 0 ? (float)shotsHit / shotsFired : 0f;

        public void Reset()
        {
            kills = headshots = shotsFired = shotsHit = damageDealt = 0;
        }

        public void Add(PlayerStats other)
        {
            kills       += other.kills;
            headshots   += other.headshots;
            shotsFired  += other.shotsFired;
            shotsHit    += other.shotsHit;
            damageDealt += other.damageDealt;
        }
    }

    [Header("Références")]
    [SerializeField] private GameManager gameManager;

    // Joueurs fournis au runtime par le GameManager.
    private PlayerCombatant _playerOne;
    private PlayerCombatant _playerTwo;

    // Stats du round en cours
    private PlayerStats _roundOne = new PlayerStats();
    private PlayerStats _roundTwo = new PlayerStats();

    // Cumul sur tout le match
    private PlayerStats _matchOne = new PlayerStats();
    private PlayerStats _matchTwo = new PlayerStats();

    // WeaponShoot récupérés depuis les combattants
    private WeaponShoot _weaponOne;
    private WeaponShoot _weaponTwo;

    // ── Événements pour la moquerie / l'UI ───────────────────
    public event Action<int, PlayerStats>         OnRoundStatsReady;   // (playerId, stats du round)
    public event Action<PlayerStats, PlayerStats> OnMatchStatsReady;   // (cumul J1, cumul J2)

    // Accès lecture
    public PlayerStats MatchStatsOne => _matchOne;
    public PlayerStats MatchStatsTwo => _matchTwo;

    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        if (gameManager == null)
            Debug.LogError("[MatchStatsTracker] GameManager non assigné !");
    }

    private void OnEnable()
    {
        if (gameManager != null)
        {
            gameManager.OnPlayersRegistered += HandlePlayersRegistered;
            gameManager.OnRoundWon          += HandleRoundWon;
            gameManager.OnMatchWon          += HandleMatchWon;
        }
    }

    private void OnDisable()
    {
        if (gameManager != null)
        {
            gameManager.OnPlayersRegistered -= HandlePlayersRegistered;
            gameManager.OnRoundWon          -= HandleRoundWon;
            gameManager.OnMatchWon          -= HandleMatchWon;
        }

        UnsubscribePlayers();
    }

    // ════════════════════════════════════════════════════════
    //  CÂBLAGE AU SPAWN DES JOUEURS
    // ════════════════════════════════════════════════════════
    private void HandlePlayersRegistered(PlayerCombatant one, PlayerCombatant two)
    {
        UnsubscribePlayers();   // sécurité anti-doublon

        _playerOne = one;
        _playerTwo = two;

        _weaponOne = _playerOne != null ? _playerOne.GetComponentInChildren<WeaponShoot>() : null;
        _weaponTwo = _playerTwo != null ? _playerTwo.GetComponentInChildren<WeaponShoot>() : null;

        if (_weaponOne != null)
        {
            _weaponOne.OnShotFired += HandleShotFiredOne;
            _weaponOne.OnShotHit   += HandleShotHitOne;
        }
        if (_weaponTwo != null)
        {
            _weaponTwo.OnShotFired += HandleShotFiredTwo;
            _weaponTwo.OnShotHit   += HandleShotHitTwo;
        }

        if (_playerOne != null && _playerOne.Health != null) _playerOne.Health.OnDeath += HandleDeath;
        if (_playerTwo != null && _playerTwo.Health != null) _playerTwo.Health.OnDeath += HandleDeath;

        // Nouveau match → compteurs à zéro.
        _roundOne.Reset();
        _roundTwo.Reset();
        _matchOne.Reset();
        _matchTwo.Reset();
    }

    private void UnsubscribePlayers()
    {
        if (_weaponOne != null)
        {
            _weaponOne.OnShotFired -= HandleShotFiredOne;
            _weaponOne.OnShotHit   -= HandleShotHitOne;
        }
        if (_weaponTwo != null)
        {
            _weaponTwo.OnShotFired -= HandleShotFiredTwo;
            _weaponTwo.OnShotHit   -= HandleShotHitTwo;
        }

        if (_playerOne != null && _playerOne.Health != null) _playerOne.Health.OnDeath -= HandleDeath;
        if (_playerTwo != null && _playerTwo.Health != null) _playerTwo.Health.OnDeath -= HandleDeath;
    }

    // ════════════════════════════════════════════════════════
    //  TIRS
    // ════════════════════════════════════════════════════════
    private void HandleShotFiredOne() => _roundOne.shotsFired++;
    private void HandleShotFiredTwo() => _roundTwo.shotsFired++;

    private void HandleShotHitOne(bool isHead, int damage)
    {
        _roundOne.shotsHit++;
        _roundOne.damageDealt += damage;
        if (isHead) _roundOne.headshots++;
    }

    private void HandleShotHitTwo(bool isHead, int damage)
    {
        _roundTwo.shotsHit++;
        _roundTwo.damageDealt += damage;
        if (isHead) _roundTwo.headshots++;
    }

    // ════════════════════════════════════════════════════════
    //  KILLS
    // ════════════════════════════════════════════════════════
    private void HandleDeath(Health victim, GameObject killer)
    {
        PlayerCombatant pc = killer != null ? killer.GetComponentInParent<PlayerCombatant>() : null;

        int scorerId = 0;
        if (pc != null && pc.Health != victim)
            scorerId = pc.Id;
        else if (victim == _playerOne?.Health)   // fallback 1v1
            scorerId = _playerTwo != null ? _playerTwo.Id : 0;
        else if (victim == _playerTwo?.Health)
            scorerId = _playerOne != null ? _playerOne.Id : 0;

        if (scorerId == 1) _roundOne.kills++;
        else if (scorerId == 2) _roundTwo.kills++;
    }

    // ════════════════════════════════════════════════════════
    //  CADENCE DU MATCH
    // ════════════════════════════════════════════════════════
    private void HandleRoundWon(int playerId)
    {
        // Verse le round dans le cumul, émet, puis remet à zéro.
        _matchOne.Add(_roundOne);
        _matchTwo.Add(_roundTwo);

        OnRoundStatsReady?.Invoke(1, _roundOne);
        OnRoundStatsReady?.Invoke(2, _roundTwo);

        _roundOne.Reset();
        _roundTwo.Reset();
    }

    private void HandleMatchWon(int winnerId)
    {
        OnMatchStatsReady?.Invoke(_matchOne, _matchTwo);
    }
}