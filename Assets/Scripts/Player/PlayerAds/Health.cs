// ============================================================
//  Health.cs
//  Projet      : Unity Escarmouche
//  Description : Gestion des PV + zones de dégâts configurables.
//                OnDeath transmet (victime, tueur).
//  Dépendances : Aucune
// ============================================================

using UnityEngine;
using System;
using System.Collections.Generic;

public class Health : MonoBehaviour
{
    // ── Stats ────────────────────────────────────────────────
    [Header("Stats")]
    [SerializeField] private int  maxHealth      = 100;
    [SerializeField] private bool destroyOnDeath = false;

    // ── Body Parts ───────────────────────────────────────────
    [Serializable]
    public class BodyPartEntry
    {
        public string    zoneName         = "Body";
        public Collider  collider;
        [Range(0.1f, 5f)]
        public float     damageMultiplier = 1f;
    }

    [Header("Zones de dégâts")]
    [SerializeField] private List<BodyPartEntry> bodyParts = new List<BodyPartEntry>();

    private Dictionary<Collider, BodyPartEntry> _bodyPartMap;

    // ── État interne ─────────────────────────────────────────
    private int        _currentHealth;
    private bool       _isDead;
    private GameObject _lastDamageDealer;

    // ── Événements ───────────────────────────────────────────
    public event Action<int, int>           OnHealthChanged;
    public event Action<Health, GameObject> OnDeath;

    // ── Propriétés ───────────────────────────────────────────
    public int   CurrentHealth => _currentHealth;
    public int   MaxHealth     => maxHealth;
    public bool  IsDead        => _isDead;
    public float HealthPercent => (float)_currentHealth / maxHealth;

    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        _currentHealth = maxHealth;
        BuildBodyPartMap();
    }

    private void BuildBodyPartMap()
    {
        _bodyPartMap = new Dictionary<Collider, BodyPartEntry>();

        foreach (BodyPartEntry entry in bodyParts)
        {
            if (entry.collider == null)
            {
                Debug.LogWarning($"[Health] ({gameObject.name}) Zone '{entry.zoneName}' — collider non assigné !");
                continue;
            }
            _bodyPartMap[entry.collider] = entry;
        }
    }

    // ════════════════════════════════════════════════════════
    //  API PUBLIQUE
    // ════════════════════════════════════════════════════════

    public void TakeDamage(int amount, GameObject instigator = null)
    {
        if (_isDead || amount <= 0) return;

        if (instigator != null) _lastDamageDealer = instigator;

        _currentHealth = Mathf.Max(0, _currentHealth - amount);
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);

        if (_currentHealth == 0) Die();
    }

    public int TakeDamageFromCollider(Collider hitCollider, int baseDamage, GameObject instigator, out string zoneName)
    {
        zoneName = "Body";

        if (_isDead || baseDamage <= 0) return 0;

        float multiplier = 1f;

        if (_bodyPartMap.TryGetValue(hitCollider, out BodyPartEntry entry))
        {
            multiplier = entry.damageMultiplier;
            zoneName   = entry.zoneName;
        }

        int finalDamage = Mathf.RoundToInt(baseDamage * multiplier);
        TakeDamage(finalDamage, instigator);
        return finalDamage;
    }

    public void Heal(int amount)
    {
        if (_isDead || amount <= 0) return;

        _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);
    }

    public void InstantKill(GameObject instigator = null)
    {
        if (_isDead) return;
        if (instigator != null) _lastDamageDealer = instigator;
        _currentHealth = 0;
        OnHealthChanged?.Invoke(0, maxHealth);
        Die();
    }

    public void ResetHealth()
    {
        _isDead           = false;
        _currentHealth    = maxHealth;
        _lastDamageDealer = null;
        OnHealthChanged?.Invoke(_currentHealth, maxHealth);
    }

    /// <summary>
    /// Force le comportement de destruction à la mort.
    /// Utilisé par PlayerCombatant pour garantir qu'un combattant
    /// se respawn au lieu de se détruire.
    /// </summary>
    public void SetDestroyOnDeath(bool value)
    {
        destroyOnDeath = value;
    }

    // ════════════════════════════════════════════════════════
    private void Die()
    {
        _isDead = true;
        OnDeath?.Invoke(this, _lastDamageDealer);

        if (destroyOnDeath)
            Destroy(gameObject, 0.1f);
    }
}