// ============================================================
//  MatchEndScreen.cs
//  Projet      : Escarmouche
//  Description : Écran de fin de match plein écran.
//                Vainqueur à gauche (sobre), perdant à droite
//                (stats + zone moquerie remplie par le générateur).
//                Gère Rejouer / Menu principal.
//  ⚠ À POSER sur un objet TOUJOURS ACTIF (Canvas ou GameManager),
//     JAMAIS sur le panneau qu'il cache.
//  Dépendances : GameManager.cs, MatchStatsTracker.cs,
//                MockeryConfig.cs, MockeryGenerator.cs, TextMeshPro
// ============================================================

using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Escarmouche.Mockery;

public class MatchEndScreen : MonoBehaviour
{
    // ── Colonne de stats (une par joueur) ────────────────────
    [Serializable]
    public class StatColumn
    {
        public TMP_Text   header;        // "vainqueur — Joueur 1"
        public TMP_Text   kills;
        public TMP_Text   headshots;
        public TMP_Text   accuracy;
        public TMP_Text   damage;
        public GameObject mockeryZone;   // réservé moquerie (perdant uniquement)
    }

    [Header("Références systèmes")]
    [SerializeField] private GameManager       gameManager;
    [SerializeField] private MatchStatsTracker statsTracker;

    [Header("Moquerie")]
    [SerializeField] private MockeryConfig mockeryConfig;
    [Tooltip("Textes situés DANS la MockeryZone de la colonne perdant.")]
    [SerializeField] private TMP_Text mockeryTitle;
    [SerializeField] private TMP_Text mockeryCommentary;

    [Header("Panneau (objet à montrer/cacher)")]
    [SerializeField] private GameObject root;          // le panneau plein écran
    [SerializeField] private TMP_Text   resultLabel;   // "Joueur X remporte le match 4–2"

    [Header("Colonnes (gauche = vainqueur, droite = perdant)")]
    [SerializeField] private StatColumn winnerColumn;
    [SerializeField] private StatColumn loserColumn;

    [Header("Boutons")]
    [SerializeField] private Button replayButton;
    [SerializeField] private Button menuButton;

    [Header("Scènes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Options")]
    [SerializeField] private bool pauseOnEnd = true;   // fige le jeu derrière l'écran

    // ════════════════════════════════════════════════════════
    private void Awake()
    {
        if (gameManager == null)
            Debug.LogError("[MatchEndScreen] GameManager non assigné !");
        if (statsTracker == null)
            Debug.LogError("[MatchEndScreen] MatchStatsTracker non assigné !");
        if (mockeryConfig == null)
            Debug.LogWarning("[MatchEndScreen] MockeryConfig non assigné — la zone moquerie restera vide.");

        // Le panneau démarre caché.
        if (root != null) root.SetActive(false);

        // Branche les boutons par code → pas de wiring manuel dans l'Inspector.
        if (replayButton != null) replayButton.onClick.AddListener(Replay);
        if (menuButton != null)   menuButton.onClick.AddListener(ReturnToMenu);
    }

    private void OnEnable()
    {
        if (gameManager != null)
            gameManager.OnMatchWon += HandleMatchWon;
    }

    private void OnDisable()
    {
        if (gameManager != null)
            gameManager.OnMatchWon -= HandleMatchWon;
    }

    // ════════════════════════════════════════════════════════
    //  AFFICHAGE
    // ════════════════════════════════════════════════════════
    private void HandleMatchWon(int winnerId)
    {
        if (statsTracker == null || root == null) return;

        int loserId = winnerId == 1 ? 2 : 1;

        // Les stats finales sont déjà accumulées quand OnMatchWon part.
        MatchStatsTracker.PlayerStats winnerStats =
            winnerId == 1 ? statsTracker.MatchStatsOne : statsTracker.MatchStatsTwo;
        MatchStatsTracker.PlayerStats loserStats =
            winnerId == 1 ? statsTracker.MatchStatsTwo : statsTracker.MatchStatsOne;

        PopulateColumn(winnerColumn, winnerId, winnerStats, true);
        PopulateColumn(loserColumn,  loserId,  loserStats,  false);

        int winnerScore = winnerId == 1 ? gameManager.ScoreOne : gameManager.ScoreTwo;
        int loserScore  = winnerId == 1 ? gameManager.ScoreTwo : gameManager.ScoreOne;

        if (resultLabel != null)
            resultLabel.text = $"Joueur {winnerId} remporte le match  {winnerScore}\u2013{loserScore}";

        // Moquerie servie au perdant.
        BuildMockery(winnerScore, loserScore, loserStats);

        root.SetActive(true);

        // Le curseur est verrouillé en jeu → on le libère pour cliquer les boutons.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        if (pauseOnEnd) Time.timeScale = 0f;
    }

    private void PopulateColumn(StatColumn col, int playerId,
                                MatchStatsTracker.PlayerStats s, bool isWinner)
    {
        if (col == null || s == null) return;

        if (col.header != null)
            col.header.text = (isWinner ? "vainqueur — " : "perdant — ") + $"Joueur {playerId}";

        if (col.kills != null)     col.kills.text     = s.kills.ToString();
        if (col.headshots != null) col.headshots.text = s.headshots.ToString();

        // % manuel : évite le signe % localisé (٪) que produit :P0.
        if (col.accuracy != null)
            col.accuracy.text = Mathf.RoundToInt(s.Accuracy * 100f) + "%";

        if (col.damage != null)    col.damage.text    = s.damageDealt.ToString();

        // Zone moquerie : visible côté perdant uniquement.
        if (col.mockeryZone != null)
            col.mockeryZone.SetActive(!isWinner);
    }

    // ════════════════════════════════════════════════════════
    //  MOQUERIE
    // ════════════════════════════════════════════════════════
    private void BuildMockery(int winnerScore, int loserScore,
                              MatchStatsTracker.PlayerStats loserStats)
    {
        // Rien à faire si la config ou les cibles texte manquent.
        if (mockeryConfig == null || loserStats == null) return;
        if (mockeryTitle == null && mockeryCommentary == null) return;

        MockeryInput input = new MockeryInput(
            winnerScore,
            loserScore,
            loserStats.Accuracy,      // 0–1
            loserStats.headshots,
            loserStats.damageDealt,
            loserStats.kills
        );

        MockeryResult result = MockeryGenerator.Generate(mockeryConfig, in input);

        if (!result.isValid) return;

        if (mockeryTitle != null)      mockeryTitle.text      = result.title;
        if (mockeryCommentary != null) mockeryCommentary.text = result.commentary;
    }

    // ════════════════════════════════════════════════════════
    //  BOUTONS
    // ════════════════════════════════════════════════════════
    public void Replay()
    {
        // ⚠ SceneManager ne réinitialise PAS timeScale → on le remet à 1 ici.
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}