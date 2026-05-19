using Photon.Pun;
using UnityEngine;

public class HoopTrigger : MonoBehaviour
{
    public Transform ballResetPoint;
    public float scoreCooldown = 1.5f;

    private bool canScore = true;

    private void OnTriggerEnter(Collider other)
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (!canScore) return;

        BasketballController ball = other.GetComponent<BasketballController>();

        if (ball != null)
        {
            canScore = false;

            int points = ball.GetLastShotPoints();
            ScoreManager.Instance.AddScore(points);

            if (ballResetPoint != null)
            {
                ball.ResetBall(ballResetPoint.position);
            }

            Invoke(nameof(ResetCooldown), scoreCooldown);
        }
    }


    private void ResetCooldown()
    {
        canScore = true;
    }
}