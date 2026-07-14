// ============================================================
//  MainMenu.cs
//  Projet      : Unity Escarmouche
//  Description : Menu principal — Solo, Split-screen, Options, Quitter
//  Dépendances : UnityEngine.SceneManagement
// ============================================================

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    // ── Panneaux ─────────────────────────────────────────────
    [Header("Panneaux UI")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject optionsPanel;

    // ── Options ───────────────────────────────────────────────
    [Header("Options")]
    [SerializeField] private Slider     volumeSlider;
    [SerializeField] private Toggle     invertYToggle;

    // ── Scènes ────────────────────────────────────────────────
    [Header("Noms de scènes")]
    [SerializeField] private string soloSceneName       = "Game";
    [SerializeField] private string splitScreenSceneName = "Game_SplitScreen";

    // ════════════════════════════════════════════════════════
    private void Start()
    {
        ShowMain();
        LoadOptions();
    }

    // ════════════════════════════════════════════════════════
    //  NAVIGATION — boutons du menu
    // ════════════════════════════════════════════════════════

    public void OnSoloClicked()
    {
        SceneManager.LoadScene(soloSceneName);
    }

    public void OnSplitScreenClicked()
    {
        SceneManager.LoadScene(splitScreenSceneName);
    }

    public void OnOptionsClicked()
    {
        mainPanel?.SetActive(false);
        optionsPanel?.SetActive(true);
    }

    public void OnBackClicked()
    {
        SaveOptions();
        ShowMain();
    }

    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ════════════════════════════════════════════════════════
    //  OPTIONS — persistance via PlayerPrefs
    // ════════════════════════════════════════════════════════
    private void SaveOptions()
    {
        if (volumeSlider  != null) PlayerPrefs.SetFloat("Volume",  volumeSlider.value);
        if (invertYToggle != null) PlayerPrefs.SetInt("InvertY", invertYToggle.isOn ? 1 : 0);
        PlayerPrefs.Save();
        AudioListener.volume = volumeSlider != null ? volumeSlider.value : 1f;
    }

    private void LoadOptions()
    {
        if (volumeSlider  != null) volumeSlider.value   = PlayerPrefs.GetFloat("Volume",  1f);
        if (invertYToggle != null) invertYToggle.isOn   = PlayerPrefs.GetInt("InvertY", 0) == 1;
        AudioListener.volume = volumeSlider != null ? volumeSlider.value : 1f;
    }

    // ════════════════════════════════════════════════════════
    private void ShowMain()
    {
        mainPanel?.SetActive(true);
        optionsPanel?.SetActive(false);
    }
}