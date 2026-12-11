using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Pulsar.UI
{
/// <summary>
/// Controls the main menu, settings navigation, high score display, and quitting the game.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private SettingsScreen settingsPanel;
    [SerializeField] private GameObject highScoreObject;

    private const string k_HighScoreText = "High Score:";

    private void OnEnable()
    {
        settingsButton.onClick.AddListener(OpenSettings);
        quitButton.onClick.AddListener(Quit);
        UpdateHighScore();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ShowMenu();
    }

    private void OnDisable()
    {
        settingsButton.onClick.RemoveListener(OpenSettings);
        quitButton.onClick.RemoveListener(Quit);
    }

    private void UpdateHighScore()
    {
        int highScore = PlayerPrefs.GetInt(UIUtilities.HighScoreKey, 0);
        if (highScore == 0)
        {
            highScoreObject.SetActive(false);
            return;
        }

        highScoreObject.GetComponentInChildren<TMP_Text>().text
            = $"{k_HighScoreText}{Environment.NewLine}{highScore.ToString()}";
    }

    private void OpenSettings()
    {
        menuPanel.SetActive(false);
        settingsPanel.gameObject.SetActive(true);
    }

    private void ShowMenu()
    {
        settingsPanel.gameObject.SetActive(false);
        menuPanel.SetActive(true);
        playButton.Select();
    }

    public void CloseSettings()
    {
        ShowMenu();
        settingsButton.Select();
    }

    private void Quit()
    {
        Application.Quit();
    }
}
}
