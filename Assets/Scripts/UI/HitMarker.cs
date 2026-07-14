// ============================================================
//  HitMarker.cs
//  Projet      : Unity Escarmouche
//  Description : Feedback visuel (sprite custom) quand un tir
//                touche — blanc normal, rouge headshot
//  Setup       : Sur un GameObject UI Image dans le Canvas
//  Dépendances : UnityEngine.UI
// ============================================================

using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class HitMarker : MonoBehaviour
{
    // ── Références ───────────────────────────────────────────
    [Header("Références")]
    [SerializeField] private Image hitmarkerImage;

    // ── Config ───────────────────────────────────────────────
    [Header("Config")]
    [SerializeField] private float displayDuration   = 0.1f;
    [SerializeField] private float headshotDuration  = 0.18f;
    [SerializeField] private float fadeSpeed         = 8f;

    [Header("Couleurs")]
    [SerializeField] private Color normalColor   = Color.white;
    [SerializeField] private Color headshotColor = Color.red;

    [Header("Scale")]
    [SerializeField] private float normalScale   = 1f;
    [SerializeField] private float headshotScale = 1.3f;   // légèrement plus grand au headshot

    // ── État interne ─────────────────────────────────────────
    private Coroutine _hideCoroutine;
    private float     _currentAlpha;

    // ════════════════════════════════════════════════════════
    //  INITIALISATION
    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        if (hitmarkerImage == null)
            hitmarkerImage = GetComponent<Image>();

        if (hitmarkerImage == null)
        {
            Debug.LogError("[HitMarker] Aucune Image assignée !");
            return;
        }

        SetAlpha(0f);
    }

    // ════════════════════════════════════════════════════════
    //  API PUBLIQUE
    // ════════════════════════════════════════════════════════

    /// <summary>
    /// Affiche le hitmarker.
    /// isHeadshot = true → rouge + légèrement plus grand + durée plus longue.
    /// </summary>
    public void ShowHit(bool isHeadshot = false)
    {
        if (hitmarkerImage == null) return;

        // Stop la coroutine de fade précédente si active
        if (_hideCoroutine != null)
            StopCoroutine(_hideCoroutine);

        // Applique couleur et scale selon le type de hit
        hitmarkerImage.color = isHeadshot ? headshotColor : normalColor;
        float scale = isHeadshot ? headshotScale : normalScale;
        hitmarkerImage.rectTransform.localScale = Vector3.one * scale;

        // Affichage instantané pleine opacité
        SetAlpha(1f);

        float duration = isHeadshot ? headshotDuration : displayDuration;
        _hideCoroutine = StartCoroutine(FadeOut(duration));
    }

    // ════════════════════════════════════════════════════════
    //  FADE OUT
    // ════════════════════════════════════════════════════════
    private IEnumerator FadeOut(float delay)
    {
        // Attend la durée d'affichage pleine opacité
        yield return new WaitForSeconds(delay);

        // Fade progressif vers 0
        while (_currentAlpha > 0.01f)
        {
            _currentAlpha = Mathf.Lerp(_currentAlpha, 0f, fadeSpeed * Time.deltaTime);
            SetAlpha(_currentAlpha);
            yield return null;
        }

        SetAlpha(0f);
    }

    // ════════════════════════════════════════════════════════
    //  UTILITAIRES
    // ════════════════════════════════════════════════════════
    private void SetAlpha(float alpha)
    {
        _currentAlpha = alpha;

        if (hitmarkerImage == null) return;

        Color c = hitmarkerImage.color;
        c.a = alpha;
        hitmarkerImage.color = c;
    }
}