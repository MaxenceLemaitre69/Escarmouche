// ============================================================
//  WeaponShoot.cs
//  Projet      : Unity Escarmouche
//  Description : Tir raycast, recul caméra, dispersion,
//                kick visuel, munitions, switch armes.
//                Transmet l'identité du tireur aux dégâts.
//                Émet OnShotFired / OnShotHit pour les stats.
//  Dépendances : WeaponData.cs, Health.cs, HitMarker.cs,
//                PlayerMovement.cs, Crosshair.cs
//  New Input System requis
// ============================================================

using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class WeaponShoot : MonoBehaviour
{
    // ── Références ───────────────────────────────────────────
    [Header("Références")]
    [SerializeField] private Camera         playerCamera;
    [SerializeField] private HitMarker      hitMarker;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Crosshair      crosshair;

    [Header("Armes")]
    [SerializeField] private WeaponData primaryWeapon;
    [SerializeField] private WeaponData secondaryWeapon;

    [Header("Transforms armes (visuels)")]
    [SerializeField] private Transform primaryWeaponTransform;
    [SerializeField] private Transform secondaryWeaponTransform;

    [Header("Effets (optionnels)")]
    [SerializeField] private ParticleSystem muzzleFlash;
    [SerializeField] private GameObject     impactEffectDefault;
    [SerializeField] private GameObject     impactEffectBlood;

    // ── Mode de jeu ──────────────────────────────────────────
    [Header("Mode de jeu")]
    [SerializeField] private bool isSteadyMode = false;

    // ── État interne ─────────────────────────────────────────
    private WeaponData _currentWeapon;
    private Transform  _currentWeaponTransform;
    private int        _currentAmmo;
    private bool       _isReloading;
    private float      _nextFireTime;
    private bool       _fireHeld;

    // Kick visuel arme
    private Vector3 _weaponDefaultLocalPos;
    private Vector3 _weaponTargetLocalPos;

    // ── Événements ───────────────────────────────────────────
    public event System.Action<int, int> OnAmmoChanged;
    public event System.Action           OnReloadStart;
    public event System.Action           OnReloadEnd;
    public event System.Action<string>   OnWeaponSwitched;

    // Stats : un coup part / un coup touche un Health
    public event System.Action            OnShotFired;            // tir tiré (dénominateur précision)
    public event System.Action<bool, int> OnShotHit;             // (isHeadshot, dégâts infligés)

    // ── Propriétés ───────────────────────────────────────────
    public int    CurrentAmmo        => _currentAmmo;
    public int    MagazineSize       => _currentWeapon != null ? _currentWeapon.magazineSize : 0;
    public bool   IsReloading        => _isReloading;
    public string CurrentWeaponName  => _currentWeapon != null ? _currentWeapon.weaponName : "";
    public float  CurrentReloadTime  => _currentWeapon != null ? _currentWeapon.reloadTime : 2f;
    public bool   IsSteadyMode       { get => isSteadyMode; set => isSteadyMode = value; }

    // ════════════════════════════════════════════════════════
    //  INITIALISATION
    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        if (playerCamera == null)
            Debug.LogError($"[WeaponShoot] ({gameObject.name}) playerCamera non assignée !");

        if (playerMovement == null)
            playerMovement = GetComponent<PlayerMovement>();
    }

    private void Start()
    {
        EquipWeapon(primaryWeapon, primaryWeaponTransform);
    }

    // ════════════════════════════════════════════════════════
    //  NEW INPUT SYSTEM — CALLBACKS (Send Messages)
    // ════════════════════════════════════════════════════════
    public void OnFire(InputValue value)
    {
        if (_currentWeapon == null) return;

        if (_currentWeapon.isAutomatic)
            _fireHeld = value.isPressed;
        else if (value.isPressed)
            TryShoot();
    }

    public void OnReload(InputValue value)
    {
        if (value.isPressed && !_isReloading && _currentAmmo < MagazineSize)
            StartCoroutine(ReloadRoutine());
    }

    public void OnSwitchWeapon(InputValue value)
    {
        if (!value.isPressed || _isReloading) return;

        if (_currentWeapon == primaryWeapon)
            EquipWeapon(secondaryWeapon, secondaryWeaponTransform);
        else
            EquipWeapon(primaryWeapon, primaryWeaponTransform);
    }

    // ════════════════════════════════════════════════════════
    //  UPDATE
    // ════════════════════════════════════════════════════════
    private void Update()
    {
        // _fireHeld est piloté par le callback OnFire (routé par PlayerInput
        // vers CE joueur uniquement). Aucune lecture souris globale ici :
        // en split-screen, elle ferait tirer les deux joueurs à la fois.
        if (_currentWeapon != null && _currentWeapon.isAutomatic && _fireHeld)
            TryShoot();

        HandleKickRecovery();
    }

    // ════════════════════════════════════════════════════════
    //  LOGIQUE DE TIR
    // ════════════════════════════════════════════════════════
    private void TryShoot()
    {
        if (_currentWeapon == null)    return;
        if (_isReloading)              return;
        if (Time.time < _nextFireTime) return;

        if (_currentAmmo <= 0)
        {
            if (!_isReloading)
                StartCoroutine(ReloadRoutine());
            return;
        }

        _nextFireTime = Time.time + _currentWeapon.fireRate;
        _currentAmmo--;
        OnAmmoChanged?.Invoke(_currentAmmo, MagazineSize);

        OnShotFired?.Invoke();   // un coup part — compte pour la précision

        PerformRaycast();
        SendRecoilToPlayer();
        ApplyKick();
        PlayMuzzleFlash();
        crosshair?.OnShoot();
    }

    private void PerformRaycast()
    {
        float baseSpread = isSteadyMode
            ? _currentWeapon.spreadSteady
            : _currentWeapon.spreadNerve;

        float spread = baseSpread;

        if (playerMovement != null)
        {
            if (!playerMovement.IsGrounded)
                spread *= _currentWeapon.spreadAirMultiplier;
            else if (playerMovement.IsSprinting)
                spread *= _currentWeapon.spreadSprintMultiplier;
            else if (playerMovement.CurrentSpeed > 0.5f)
                spread *= _currentWeapon.spreadWalkMultiplier;
        }

        Vector2 spreadOffset  = Random.insideUnitCircle * spread;
        Vector3 viewportPoint = new Vector3(0.5f + spreadOffset.x, 0.5f + spreadOffset.y, 0f);
        Ray ray = playerCamera.ViewportPointToRay(viewportPoint);

        if (!Physics.Raycast(ray, out RaycastHit hit, _currentWeapon.range)) return;

        SpawnImpactEffect(hit);

        Health health = hit.collider.GetComponentInParent<Health>();
        if (health != null)
        {
            // gameObject = ce joueur (racine) → identité du tueur transmise de bout en bout
            int dealt = health.TakeDamageFromCollider(
                hit.collider,
                _currentWeapon.damage,
                gameObject,
                out string zoneName
            );

            bool isHead = zoneName == "Head";
            hitMarker?.ShowHit(isHead);
            OnShotHit?.Invoke(isHead, dealt);   // un coup touche — HS + dégâts
        }
    }

    // ════════════════════════════════════════════════════════
    //  RECUL
    // ════════════════════════════════════════════════════════
    private void SendRecoilToPlayer()
    {
        if (playerMovement == null) return;

        float vertical = isSteadyMode
            ? _currentWeapon.recoilVertical_Steady
            : _currentWeapon.recoilVertical;

        float horizontal = isSteadyMode
            ? _currentWeapon.recoilHorizontal_Steady
            : _currentWeapon.recoilHorizontal;

        float recovery = isSteadyMode
            ? _currentWeapon.recoilRecovery_Steady
            : _currentWeapon.recoilRecovery;

        playerMovement.AddRecoil(
            vertical,
            Random.Range(-horizontal, horizontal),
            recovery
        );
    }

    // ════════════════════════════════════════════════════════
    //  KICK VISUEL ARME
    // ════════════════════════════════════════════════════════
    private void ApplyKick()
    {
        if (_currentWeaponTransform == null) return;
        _weaponTargetLocalPos = _weaponDefaultLocalPos - Vector3.forward * _currentWeapon.kickAmount;
    }

    private void HandleKickRecovery()
    {
        if (_currentWeaponTransform == null || _currentWeapon == null) return;

        _currentWeaponTransform.localPosition = Vector3.Lerp(
            _currentWeaponTransform.localPosition,
            _weaponTargetLocalPos,
            _currentWeapon.kickRecovery * Time.deltaTime
        );

        _weaponTargetLocalPos = Vector3.Lerp(
            _weaponTargetLocalPos,
            _weaponDefaultLocalPos,
            _currentWeapon.kickRecovery * Time.deltaTime
        );
    }

    // ════════════════════════════════════════════════════════
    //  SWITCH ARME
    // ════════════════════════════════════════════════════════
    private void EquipWeapon(WeaponData data, Transform weaponTransform)
    {
        if (data == null) return;

        _currentWeapon          = data;
        _currentWeaponTransform = weaponTransform;
        _currentAmmo            = data.magazineSize;
        _isReloading            = false;
        _fireHeld               = false;

        if (_currentWeaponTransform != null)
            _weaponDefaultLocalPos = _currentWeaponTransform.localPosition;

        if (primaryWeaponTransform != null)
            primaryWeaponTransform.gameObject.SetActive(data == primaryWeapon);
        if (secondaryWeaponTransform != null)
            secondaryWeaponTransform.gameObject.SetActive(data == secondaryWeapon);

        OnAmmoChanged?.Invoke(_currentAmmo, data.magazineSize);
        OnWeaponSwitched?.Invoke(data.weaponName);
    }

    // ════════════════════════════════════════════════════════
    //  RECHARGEMENT
    // ════════════════════════════════════════════════════════
    private IEnumerator ReloadRoutine()
    {
        _isReloading = true;
        _fireHeld    = false;
        OnReloadStart?.Invoke();
        Debug.Log("[WeaponShoot] ReloadStart déclenché");

        yield return new WaitForSeconds(_currentWeapon.reloadTime);

        _currentAmmo = _currentWeapon.magazineSize;
        _isReloading = false;
        OnAmmoChanged?.Invoke(_currentAmmo, MagazineSize);
        OnReloadEnd?.Invoke();
        Debug.Log("[WeaponShoot] ReloadEnd déclenché");
    }

    // ════════════════════════════════════════════════════════
    //  EFFETS
    // ════════════════════════════════════════════════════════
    private void SpawnImpactEffect(RaycastHit hit)
    {
        bool isLiving  = hit.collider.GetComponentInParent<Health>() != null;
        GameObject pfx = isLiving ? impactEffectBlood : impactEffectDefault;

        if (pfx == null) return;

        GameObject fx = Instantiate(pfx, hit.point, Quaternion.LookRotation(hit.normal));
        Destroy(fx, 2f);
    }

    private void PlayMuzzleFlash()
    {
        if (muzzleFlash != null)
            muzzleFlash.Play();
    }

    // ════════════════════════════════════════════════════════
    //  UTILITAIRES PUBLICS
    // ════════════════════════════════════════════════════════
    public void SetGameMode(bool steadyMode)
    {
        isSteadyMode = steadyMode;
    }

    /// <summary>
    /// Remet l'arme à zéro pour un nouveau round : coupe un reload en cours,
    /// ré-équipe l'arme primaire et refait le plein de munitions.
    /// </summary>
    public void ResetWeaponState()
    {
        StopAllCoroutines();
        _isReloading = false;
        _fireHeld    = false;
        EquipWeapon(primaryWeapon, primaryWeaponTransform);
    }
}