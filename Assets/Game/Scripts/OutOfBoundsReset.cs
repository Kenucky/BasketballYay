using Photon.Pun;
using UnityEngine;

public class OutOfBoundsReset : MonoBehaviour
{
    public Transform ballResetPoint;

    private void OnTriggerEnter(Collider other)
    {
        if (!PhotonNetwork.IsMasterClient) return;

        BasketballController ball = other.GetComponent<BasketballController>();

        if (ball != null && ballResetPoint != null)
        {
            ball.ResetBall(ballResetPoint.position);
        }
    }
}