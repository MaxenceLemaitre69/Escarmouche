// ============================================================
//  LobbyController.cs
//  Projet      : Escarmouche
//  Description : Écran d'attente des joueurs. Affiche l'état
//                de chaque slot et charge la scène de jeu
//                quand les deux joueurs ont rejoint.
//  Dépendances : PlayerSpawnHandler.cs, TextMeshPro
// ============================================================

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LobbyController : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private PlayerSpawnHandler spawnHandler;

    [Header("UI")]
    [SerializeField] private TMP_Text slotOneLabel;
    [SerializeField] private TMP_Text slotTwoLabel;
    [SerializeField] private TMP_Text hintLabel;

    [Header("Textes")]
    [SerializeField] private string waitingText = "En attente…";
    [SerializeField] private string readyText   = "Prêt";
    [SerializeField] private string hintWaiting = "Appuyez sur une touche pour rejoindre";
    [SerializeField] private string hintStarting = "Lancement…";

    [Header("Scène")]
    [SerializeField] private string gameSceneName = "SceneAimTest";
    [Tooltip("Délai avant chargement, pour laisser voir le second 'Prêt'.")]
    [SerializeField] private float startDelay = 1.2f;

    private bool _starting;

    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        if (spawnHandler == null)
            Debug.LogError("[LobbyController] PlayerSpawnHandler non assigné !");
    }

    private void OnEnable()
    {
        if (spawnHandler != null)
        {
            spawnHandler.OnPlayerJoined     += HandlePlayerJoined;
            spawnHandler.OnBothPlayersReady += HandleBothReady;
        }
    }

    private void OnDisable()
    {
        if (spawnHandler != null)
        {
            spawnHandler.OnPlayerJoined     -= HandlePlayerJoined;
            spawnHandler.OnBothPlayersReady -= HandleBothReady;
        }
    }

    private void Start()
    {
        RefreshLabels();
    }

    // ════════════════════════════════════════════════════════
    private void HandlePlayerJoined(int playerId)
    {
        RefreshLabels();
    }

    private void HandleBothReady(PlayerCombatant one, PlayerCombatant two)
    {
        if (_starting) return;
        _starting = true;

        RefreshLabels();
        if (hintLabel != null) hintLabel.text = hintStarting;

        StartCoroutine(LoadGameRoutine());
    }

    private IEnumerator LoadGameRoutine()
    {
        yield return new WaitForSeconds(startDelay);
        SceneManager.LoadScene(gameSceneName);
    }

    // ════════════════════════════════════════════════════════
    private void RefreshLabels()
    {
        int count = spawnHandler != null ? spawnHandler.Combatants.Count : 0;

        if (slotOneLabel != null)
            slotOneLabel.text = $"Joueur 1 — {(count >= 1 ? readyText : waitingText)}";

        if (slotTwoLabel != null)
            slotTwoLabel.text = $"Joueur 2 — {(count >= 2 ? readyText : waitingText)}";

        if (hintLabel != null && !_starting)
            hintLabel.text = count >= 2 ? hintStarting : hintWaiting;
    }
}