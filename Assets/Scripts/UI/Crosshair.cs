// ============================================================
//  Crosshair.cs
//  Projet      : Unity Escarmouche
//  Description : Viseur permanent — spread dynamique selon
//                mouvement, saut, sprint et tir
//  Dépendances : UnityEngine.UI, PlayerMovement.cs
// ============================================================

using UnityEngine;
using UnityEngine.UI;

public class Crosshair : MonoBehaviour
{
    // ── Références ───────────────────────────────────────────
    [Header("Références")]
    [SerializeField] private RectTransform  topBar;
    [SerializeField] private RectTransform  bottomBar;
    [SerializeField] private RectTransform  leftBar;
    [SerializeField] private RectTransform  rightBar;
    [SerializeField] private PlayerMovement playerMovement;

    // ── Config visuelle ──────────────────────────────────────
    [Header("Config")]
    [SerializeField] private Color crosshairColor  = Color.white;
    [SerializeField] private float barLength       = 8f;
    [SerializeField] private float barThickness    = 2f;
    [SerializeField] private float spreadSmoothing = 8f;

    [Header("Spread par état")]
    [SerializeField] private float spreadIdle      = 6f;    // immobile
    [SerializeField] private float spreadWalk      = 12f;   // marche
    [SerializeField] private float spreadSprint    = 22f;   // sprint
    [SerializeField] private float spreadAir       = 28f;   // dans les airs
    [SerializeField] private float spreadShoot     = 8f;    // ajout par tir

    // ── État interne ─────────────────────────────────────────
    private float _currentSpread;
    private float _shootSpreadAccum;   // spread accumulé par les tirs

    // ════════════════════════════════════════════════════════
    //  INITIALISATION
    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        if (playerMovement == null)
            playerMovement = GetComponentInParent<PlayerMovement>();

        _currentSpread = spreadIdle;

        SetupBars();
        ApplyColor();
    }

    // ════════════════════════════════════════════════════════
    //  UPDATE
    // ════════════════════════════════════════════════════════
    private void Update()
    {
        UpdateSpread();
        ApplySpread();
    }

    // ════════════════════════════════════════════════════════
    //  SPREAD DYNAMIQUE
    // ════════════════════════════════════════════════════════
    private void UpdateSpread()
    {
        float targetSpread = spreadIdle;

        if (playerMovement != null)
        {
            bool  isGrounded  = playerMovement.IsGrounded;
            bool  isSprinting = playerMovement.IsSprinting;
            float speed       = playerMovement.CurrentSpeed;

            if (!isGrounded)
                targetSpread = spreadAir;
            else if (isSprinting)
                targetSpread = spreadSprint;
            else if (speed > 0.5f)
                targetSpread = spreadWalk;
            else
                targetSpread = spreadIdle;
        }

        // Ajoute le spread accumulé par les tirs
        targetSpread += _shootSpreadAccum;

        // Résorbe le spread de tir progressivement
        _shootSpreadAccum = Mathf.Lerp(_shootSpreadAccum, 0f, spreadSmoothing * Time.deltaTime);

        // Lisse vers la cible
        _currentSpread = Mathf.Lerp(_currentSpread, targetSpread, spreadSmoothing * Time.deltaTime);
    }

    private void ApplySpread()
    {
        if (topBar    != null) topBar.anchoredPosition    = new Vector2(0f,  _currentSpread);
        if (bottomBar != null) bottomBar.anchoredPosition = new Vector2(0f, -_currentSpread);
        if (leftBar   != null) leftBar.anchoredPosition   = new Vector2(-_currentSpread, 0f);
        if (rightBar  != null) rightBar.anchoredPosition  = new Vector2( _currentSpread, 0f);
    }

    // ════════════════════════════════════════════════════════
    //  SETUP BARRES
    // ════════════════════════════════════════════════════════
    private void SetupBars()
    {
        SetupBar(topBar,    barThickness, barLength);
        SetupBar(bottomBar, barThickness, barLength);
        SetupBar(leftBar,   barLength,    barThickness);
        SetupBar(rightBar,  barLength,    barThickness);
    }

    private void SetupBar(RectTransform bar, float width, float height)
    {
        if (bar == null) return;
        bar.sizeDelta = new Vector2(width, height);
    }

    // ════════════════════════════════════════════════════════
    //  COULEUR
    // ════════════════════════════════════════════════════════
    private void ApplyColor()
    {
        SetBarColor(topBar);
        SetBarColor(bottomBar);
        SetBarColor(leftBar);
        SetBarColor(rightBar);
    }

    private void SetBarColor(RectTransform bar)
    {
        if (bar == null) return;
        Image img = bar.GetComponent<Image>();
        if (img != null) img.color = crosshairColor;
    }

    // ════════════════════════════════════════════════════════
    //  API PUBLIQUE
    // ════════════════════════════════════════════════════════

    /// <summary>Appelé par WeaponShoot au moment du tir.</summary>
    public void OnShoot()
    {
        _shootSpreadAccum += spreadShoot;
    }

    /// <summary>Change la couleur du crosshair.</summary>
    public void SetColor(Color color)
    {
        crosshairColor = color;
        ApplyColor();
    }

    /// <summary>Retourne le spread actuel normalisé (0-1) — utile pour WeaponShoot.</summary>
    public float GetSpreadNormalized()
    {
        return Mathf.InverseLerp(spreadIdle, spreadAir, _currentSpread);
    }
}