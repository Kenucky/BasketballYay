using Photon.Pun;
using TMPro;
using UnityEngine;

public class ScoreManager : MonoBehaviourPun
{
    public static ScoreManager Instance;

    public TextMeshProUGUI scoreText;
    private int teamScore = 0;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        UpdateScoreUI();
    }

    public void AddScore(int points)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        teamScore += points;
        photonView.RPC("RPC_UpdateScore", RpcTarget.AllBuffered, teamScore);
    }

    [PunRPC]
    private void RPC_UpdateScore(int newScore)
    {
        teamScore = newScore;
        UpdateScoreUI();
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + teamScore;
        }
    }
}