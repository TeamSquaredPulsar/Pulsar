using NaughtyAttributes;
using Pulsar.Hostile;
using Pulsar.Player;
using UnityEngine;
using TMPro;

namespace Pulsar.UI
{
/// <summary>
/// UI Class for displaying gameplay UI. Handles toggling child objects
/// based on player state.
/// </summary>
public class GamePlayUI : MonoBehaviour
{
    [Header("Gameplay")]
    [SerializeField]
    private TMP_Text scoreText;

    [SerializeField]
    private GameObject scoreObject;

    [Header("Player Loss")]
    [SerializeField]
    private TMP_Text finalScoreText;

    [SerializeField]
    private GameObject playerLossObject;

    [SerializeField]
    [ReadOnly]
    private int score;

    private const string k_ScoreString = "Score:";
    private int _currentHighScore;

    private void OnEnable()
    {
        EnemyController.EnemyDefeatedEvent += UpdateScore;
        PlayerController.PlayerLossEvent += OnPlayerLoss;
        SetupScore();
        _currentHighScore = PlayerPrefs.GetInt(UIUtilities.HighScoreKey, 0);
    }

    private void OnDisable()
    {
        EnemyController.EnemyDefeatedEvent -= UpdateScore;
        PlayerController.PlayerLossEvent -= OnPlayerLoss;
    }

    private void UpdateScore(EnemyController _, int killPoints)
    {
        score += killPoints;
        scoreText.text = $"{k_ScoreString} {score}";
    }

    private void SetupScore()
    {
        scoreObject.SetActive(true);
        playerLossObject.SetActive(false);
        score = 0;
        UpdateScore(null, 0);
    }

    private void OnPlayerLoss(PlayerController _)
    {
        playerLossObject.SetActive(true);
        finalScoreText.text = $"Final {k_ScoreString} {score}";
        if (score > _currentHighScore)
        {
            PlayerPrefs.SetInt(UIUtilities.HighScoreKey, score);
            PlayerPrefs.Save();
        }
        // [CB] We need to hold on to the score object until we get its text.
        scoreObject.SetActive(false);
    }
}
}
