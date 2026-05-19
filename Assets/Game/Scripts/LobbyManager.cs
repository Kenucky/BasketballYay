using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class LobbyManager : MonoBehaviourPunCallbacks
{
    [Header("UI References")]
    public TextMeshProUGUI roomCodeText;
    public TextMeshProUGUI[] playerNameTexts; // 4 elements
    public Button readyButton;
    public Button leaveButton;
    public TextMeshProUGUI statusText;

    private Dictionary<int, bool> playerReady = new Dictionary<int, bool>();
    private bool isReady = false;
    private bool isGameStarting = false;

    private void Start()
    {
        leaveButton.onClick.AddListener(LeaveRoom);
        readyButton.onClick.AddListener(ToggleReady);

        // Show room code
        if (PhotonNetwork.CurrentRoom != null)
        {
            roomCodeText.text = $"Room Code: {PhotonNetwork.CurrentRoom.Name}";
        }

        // Enable auto scene sync
        PhotonNetwork.AutomaticallySyncScene = true;

        UpdatePlayerList();
        StartCoroutine(RefreshUI());
    }

    private IEnumerator RefreshUI()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.5f);
            if (PhotonNetwork.CurrentRoom != null)
            {
                UpdatePlayerList();
                CheckAutoStart();
            }
        }
    }

    private void UpdatePlayerList()
    {
        if (PhotonNetwork.CurrentRoom == null) return;

        var players = PhotonNetwork.CurrentRoom.Players.Values.ToList();
        int masterId = PhotonNetwork.MasterClient.ActorNumber;

        for (int i = 0; i < playerNameTexts.Length; i++)
        {
            if (i < players.Count)
            {
                string playerName = players[i].NickName;
                bool isHost = (players[i].ActorNumber == masterId);
                bool isPlayerReady = playerReady.ContainsKey(players[i].ActorNumber) && playerReady[players[i].ActorNumber];

                // Show name, host status, and ready status (NO "vox" or box characters)
                string hostTag = isHost ? " -Host-" : "";
                string colorTag = isPlayerReady ? "<color=green>" : "<color=yellow>";

                playerNameTexts[i].text = $"{colorTag}{playerName}{hostTag}</color>";
            }
            else
            {
                playerNameTexts[i].text = "<color=grey>Waiting...</color>";
            }
        }

        int readyCount = playerReady.Values.Count(x => x);
        statusText.text = $"Players: {players.Count}/4 | Ready: {readyCount}/{players.Count}";
    }

    private void ToggleReady()
    {
        isReady = !isReady;
        readyButton.GetComponentInChildren<TMPro.TextMeshProUGUI>().text = isReady ? "READY" : "NOT READY";

        // Update ready color
        var colors = readyButton.colors;
        colors.normalColor = isReady ? Color.green : Color.red;
        readyButton.colors = colors;

        // Send ready status to all via RPC
        photonView.RPC("RPC_SetPlayerReady", RpcTarget.All, PhotonNetwork.LocalPlayer.ActorNumber, isReady);
    }

    [PunRPC]
    private void RPC_SetPlayerReady(int actorNumber, bool ready)
    {
        playerReady[actorNumber] = ready;
        UpdatePlayerList();
    }

    private void CheckAutoStart()
    {
        // Don't check if game is already starting
        if (isGameStarting) return;

        // Only master client triggers auto-start
        if (!PhotonNetwork.IsMasterClient) return;

        // Need at least 2 players
        if (PhotonNetwork.CurrentRoom.Players.Count < 2) return;

        // Check if all players are ready
        bool allReady = true;
        foreach (var player in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (!playerReady.ContainsKey(player.ActorNumber) || !playerReady[player.ActorNumber])
            {
                allReady = false;
                break;
            }
        }

        // If all players are ready, start the game
        if (allReady)
        {
            StartGame();
        }
    }

    private void StartGame()
    {
        if (isGameStarting) return;
        isGameStarting = true;

        Debug.Log("All players ready! Auto-starting game for ALL players!");
        statusText.text = "All ready! Starting game...";

        // Load the game scene for ALL players
        PhotonNetwork.LoadLevel("03_Game");
    }

    private void LeaveRoom()
    {
        PhotonNetwork.LeaveRoom();
    }

    public override void OnLeftRoom()
    {
        PhotonNetwork.LoadLevel("01_LandingPage");
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        UpdatePlayerList();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        playerReady.Remove(otherPlayer.ActorNumber);
        UpdatePlayerList();
    }
}