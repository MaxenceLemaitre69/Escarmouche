// ============================================================
//  PlayerHUD.cs
//  Projet      : Unity Escarmouche
//  Description : HUD joueur — barre de vie, munitions,
//                barre de rechargement, nom de l'arme
//  Position    : Bas gauche
//  Dépendances : Health.cs, WeaponShoot.cs, TextMeshPro
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class PlayerHUD : MonoBehaviour
{
    // ── Vie ──────────────────────────────────────────────────
    [Header("Vie")]
    [SerializeField] private Image    healthBarFill;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Color    healthColorFull = Color.green;
    [SerializeField] private Color    healthColorMid  = Color.yellow;
    [SerializeField] private Color    healthColorLow  = Color.red;

    // ── Munitions ────────────────────────────────────────────
    [Header("Munitions")]
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private TMP_Text weaponNameText;

    // ── Rechargement ─────────────────────────────────────────
    [Header("Rechargement")]
    [SerializeField] private GameObject reloadBarRoot;
    [SerializeField] private Image      reloadBarFill;
    [SerializeField] private TMP_Text   reloadText;

    // ── Références systèmes ──────────────────────────────────
    [Header("Références")]
    [SerializeField] private Health      health;
    [SerializeField] private WeaponShoot weaponShoot;

    // ── État interne ─────────────────────────────────────────
    private Coroutine _reloadCoroutine;

    // ════════════════════════════════════════════════════════
    //  INITIALISATION
    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        if (health == null)
            health = GetComponentInParent<Health>();

        if (weaponShoot == null)
            weaponShoot = GetComponentInParent<WeaponShoot>();

        if (health == null)
            Debug.LogError("[PlayerHUD] Aucun Health trouvé !");

        if (weaponShoot == null)
            Debug.LogError("[PlayerHUD] Aucun WeaponShoot trouvé !");
    }

    private void Start()
    {
        SubscribeEvents();

        // Initialisation affichage
        if (health != null)
            UpdateHealth(health.CurrentHealth, health.MaxHealth);

        if (weaponShoot != null)
        {
            UpdateAmmo(weaponShoot.CurrentAmmo, weaponShoot.MagazineSize);
            UpdateWeaponName(weaponShoot.CurrentWeaponName);
        }

        // Cache la barre de rechargement au départ — forcé
        StopReloadBar();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
    }

    // ════════════════════════════════════════════════════════
    //  ABONNEMENTS
    // ════════════════════════════════════════════════════════
    private void SubscribeEvents()
    {
        // Désabonne d'abord pour éviter les doublons
        UnsubscribeEvents();

        if (health != null)
        {
            health.OnHealthChanged += UpdateHealth;
            health.OnDeath         += OnPlayerDeath;
        }

        if (weaponShoot != null)
        {
            weaponShoot.OnAmmoChanged    += UpdateAmmo;
            weaponShoot.OnWeaponSwitched += UpdateWeaponName;
            weaponShoot.OnReloadStart    += StartReloadBar;
            weaponShoot.OnReloadEnd      += StopReloadBar;
        }
    }

    private void UnsubscribeEvents()
    {
        if (health != null)
        {
            health.OnHealthChanged -= UpdateHealth;
            health.OnDeath         -= OnPlayerDeath;
        }

        if (weaponShoot != null)
        {
            weaponShoot.OnAmmoChanged    -= UpdateAmmo;
            weaponShoot.OnWeaponSwitched -= UpdateWeaponName;
            weaponShoot.OnReloadStart    -= StartReloadBar;
            weaponShoot.OnReloadEnd      -= StopReloadBar;
        }
    }

    // ════════════════════════════════════════════════════════
    //  VIE
    // ════════════════════════════════════════════════════════
    private void UpdateHealth(int current, int max)
    {
        float percent = (float)current / max;

        if (healthBarFill != null)
        {
            healthBarFill.fillAmount = percent;
            healthBarFill.color = Color.Lerp(
                Color.Lerp(healthColorLow, healthColorMid, percent * 2f),
                healthColorFull,
                Mathf.Clamp01(percent * 2f - 1f)
            );
        }

        if (healthText != null)
            healthText.text = $"{current} / {max}";
    }

    // Signature alignée sur Health.OnDeath : Action<Health, GameObject>.
    // Le HUD n'utilise pas les paramètres, mais doit les accepter.
    private void OnPlayerDeath(Health victim, GameObject killer)
    {
        if (healthBarFill != null)
            healthBarFill.color = Color.gray;

        if (healthText != null)
            healthText.text = "MORT";
    }

    // ════════════════════════════════════════════════════════
    //  MUNITIONS
    // ════════════════════════════════════════════════════════
    private void UpdateAmmo(int current, int max)
    {
        if (ammoText == null) return;

        ammoText.color = current <= Mathf.CeilToInt(max * 0.2f)
            ? Color.red
            : Color.white;

        ammoText.text = $"{current} / {max}";
    }

    private void UpdateWeaponName(string weaponName)
    {
        if (weaponNameText != null)
            weaponNameText.text = weaponName.ToUpper();
    }

    // ════════════════════════════════════════════════════════
    //  BARRE DE RECHARGEMENT
    // ════════════════════════════════════════════════════════
    private void StartReloadBar()
    {
        if (reloadBarRoot == null) return;

        if (_reloadCoroutine != null)
        {
            StopCoroutine(_reloadCoroutine);
            _reloadCoroutine = null;
        }

        reloadBarRoot.SetActive(true);

        if (reloadText != null)
            reloadText.text = "RECHARGEMENT";

        if (reloadBarFill != null)
            reloadBarFill.fillAmount = 0f;

        float duration = weaponShoot != null ? weaponShoot.CurrentReloadTime : 2f;
        _reloadCoroutine = StartCoroutine(AnimateReloadBar(duration));
    }

    private void StopReloadBar()
    {
        if (_reloadCoroutine != null)
        {
            StopCoroutine(_reloadCoroutine);
            _reloadCoroutine = null;
        }

        if (reloadBarFill != null)
            reloadBarFill.fillAmount = 0f;

        if (reloadBarRoot != null)
            reloadBarRoot.SetActive(false);
    }

    private IEnumerator AnimateReloadBar(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            if (reloadBarFill != null)
                reloadBarFill.fillAmount = Mathf.Clamp01(elapsed / duration);

            yield return null;
        }

        if (reloadBarFill != null)
            reloadBarFill.fillAmount = 1f;

        _reloadCoroutine = null;
    }
}