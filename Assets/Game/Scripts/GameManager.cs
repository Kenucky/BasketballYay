using Photon.Pun;
using Photon.Realtime;
using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviourPunCallbacks
{
    [Header("Spawn Points")]
    public Transform[] spawnPoints;

    private bool hasSpawned = false;

    private void Start()
    {
        Debug.Log($"GameManager Start - Player: {PhotonNetwork.NickName}, IsConnected: {PhotonNetwork.IsConnected}, InRoom: {PhotonNetwork.InRoom}");

        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            StartCoroutine(SpawnPlayer());
        }
        else
        {
            Debug.LogError("Not connected to Photon or not in a room!");
        }

        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.Instantiate("Basketball", ballSpawnPoint.position, Quaternion.identity);
        }
    }

    [Header("Basketball")]
    public Transform ballSpawnPoint;
    

    private IEnumerator SpawnPlayer()
    {
        yield return new WaitForSeconds(0.5f);

        if (hasSpawned) yield break;
        hasSpawned = true;

        Vector3 spawnPosition = GetSpawnPosition();
        Debug.Log($"Spawning player {PhotonNetwork.NickName} at position: {spawnPosition}");

        GameObject player = PhotonNetwork.Instantiate("Player", spawnPosition, Quaternion.identity);

        if (player == null)
        {
            Debug.LogError("Failed to spawn player! Check if Player prefab is in Resources folder and has PhotonView component.");
        }
        else
        {
            Debug.Log($"Player spawned successfully: {player.name}");
        }
    }

    private Vector3 GetSpawnPosition()
    {
        if (spawnPoints != null && spawnPoints.Length > 0 && spawnPoints[0] != null)
        {
            // Use player's ActorNumber to determine spawn point (guarantees different spots)
            int playerId = PhotonNetwork.LocalPlayer.ActorNumber;
            int index = (playerId - 1) % spawnPoints.Length;
            Debug.Log($"Player ID: {playerId}, Assigned Spawn Index: {index}");
            return spawnPoints[index].position;
        }

        // Fallback position - match your court height
        return new Vector3(0, 23.5f, -8);
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log($"Player entered game room: {newPlayer.NickName}");
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log($"Player left game room: {otherPlayer.NickName}");
    }
}