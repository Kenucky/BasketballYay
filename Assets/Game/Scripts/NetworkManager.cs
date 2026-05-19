using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class NetworkManager : MonoBehaviourPunCallbacks
{
    [Header("UI References")]
    public TMP_InputField playerNameInput;
    public TMP_InputField roomCodeInput;
    public Button confirmNameButton;
    public Button createRoomButton;
    public Button joinRoomButton;
    public TextMeshProUGUI statusText;

    [Header("Settings")]
    public int maxPlayersPerRoom = 4;

    private string generatedRoomCode;
    private bool nameConfirmed = false;

    private void Start()
    {
        // Add button listeners
        confirmNameButton.onClick.AddListener(ConfirmName);
        createRoomButton.onClick.AddListener(CreateRoom);
        joinRoomButton.onClick.AddListener(JoinRoom);

        // Disable room buttons until name is confirmed
        SetRoomButtonsActive(false);

        // Load saved name
        if (PlayerPrefs.HasKey("PlayerName"))
        {
            playerNameInput.text = PlayerPrefs.GetString("PlayerName");
        }

        // Connect to Photon
        PhotonNetwork.ConnectUsingSettings();
    }

    private void ConfirmName()
    {
        string playerName = playerNameInput.text.Trim();
        if (string.IsNullOrEmpty(playerName))
        {
            playerName = "Player" + Random.Range(1000, 9999);
        }

        PlayerPrefs.SetString("PlayerName", playerName);
        PhotonNetwork.NickName = playerName;
        nameConfirmed = true;

        statusText.text = $"Name set to: {playerName}";
        SetRoomButtonsActive(true);
    }

    private void SetRoomButtonsActive(bool active)
    {
        createRoomButton.interactable = active;
        joinRoomButton.interactable = active;
        roomCodeInput.interactable = active;
    }

    private void CreateRoom()
    {
        if (!nameConfirmed)
        {
            statusText.text = "Confirm your name first!";
            return;
        }

        generatedRoomCode = Random.Range(100000, 999999).ToString();
        statusText.text = $"Creating room with code: {generatedRoomCode}";

        RoomOptions options = new RoomOptions();
        options.MaxPlayers = (byte)maxPlayersPerRoom;
        options.IsVisible = true;
        options.IsOpen = true;

        PhotonNetwork.CreateRoom(generatedRoomCode, options, TypedLobby.Default);
    }

    private void JoinRoom()
    {
        if (!nameConfirmed)
        {
            statusText.text = "Confirm your name first!";
            return;
        }

        string roomCode = roomCodeInput.text.Trim();
        if (string.IsNullOrEmpty(roomCode))
        {
            statusText.text = "Enter a room code!";
            return;
        }

        statusText.text = $"Joining room: {roomCode}";
        PhotonNetwork.JoinRoom(roomCode);
    }

    public override void OnConnectedToMaster()
    {
        statusText.text = "Connected! Confirm your name.";
    }

    public override void OnCreatedRoom()
    {
        statusText.text = $"Room created! Code: {generatedRoomCode}";
        PlayerPrefs.SetString("CurrentRoomCode", generatedRoomCode);
        PhotonNetwork.LoadLevel("02_Lobby");
    }

    public override void OnJoinedRoom()
    {
        statusText.text = "Joined room! Loading lobby...";
        PhotonNetwork.LoadLevel("02_Lobby");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        statusText.text = $"Failed to join: {message}";
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        statusText.text = $"Failed to create room: {message}";
    }
}