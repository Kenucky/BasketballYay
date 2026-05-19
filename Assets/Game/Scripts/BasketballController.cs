using Photon.Pun;
using UnityEngine;

public class BasketballController : MonoBehaviourPun
{
    public float pickupDistance = 2f;
    public float shootForce = 10f;
    public float upwardForce = 5f;
    public float passForce = 7f;

    private Rigidbody rb;
    private bool isHeld = false;
    private int holderViewID = -1;
    private Transform currentHoldPoint;
    private Transform hoopTarget;

    public float threePointDistance = 7f;
    private int lastShotPoints = 2;

    [Header("Dribble")]
    public float dribbleSpeed = 8f;
    public float dribbleHeight = 0.7f;
    public float dribbleForwardOffset = 0.4f;

    [Header("Charge Shot")]
    public float minShotPower = 0.6f;
    public float maxShotPower = 1.5f;
    public float maxChargeTime = 1.5f;

    private bool isCharging = false;
    private float chargeStartTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        GameObject target = GameObject.Find("HoopTarget");

        if (target != null)
        {
            hoopTarget = target.transform;
        }
    }

    private void Update()
    {
        if (!photonView.IsMine) return;

        if (isHeld && currentHoldPoint != null)
        {
            Vector3 basePosition = currentHoldPoint.position;

            float bounce = Mathf.Abs(Mathf.Sin(Time.time * dribbleSpeed)) * dribbleHeight;

            Vector3 dribblePosition = basePosition 
                                    + currentHoldPoint.forward * dribbleForwardOffset 
                                    + Vector3.down * bounce;

            transform.position = dribblePosition;
            transform.rotation = currentHoldPoint.rotation;
        }
    }

    public void StartCharging(int playerViewID)
    {
        if (!isHeld || holderViewID != playerViewID) return;

        isCharging = true;
        chargeStartTime = Time.time;
    }

    public void ReleaseShot(int playerViewID, Vector3 direction)
    {
        if (!isHeld || holderViewID != playerViewID) return;
        if (!isCharging) return;

        isCharging = false;

        float heldTime = Time.time - chargeStartTime;
        float chargePercent = Mathf.Clamp01(heldTime / maxChargeTime);
        float powerMultiplier = Mathf.Lerp(minShotPower, maxShotPower, chargePercent);

        if (hoopTarget != null)
        {
            Vector3 playerFlat = new Vector3(transform.position.x, 0, transform.position.z);
            Vector3 hoopFlat = new Vector3(hoopTarget.position.x, 0, hoopTarget.position.z);

            float distanceToHoop = Vector3.Distance(playerFlat, hoopFlat);

            lastShotPoints = distanceToHoop >= threePointDistance ? 3 : 2;
            photonView.RPC("RPC_SetLastShotPoints", RpcTarget.AllBuffered, lastShotPoints);

            float arcHeight = Mathf.Clamp(distanceToHoop * 0.45f * powerMultiplier, 2.5f, 8f);

            Vector3 velocity = CalculateArcVelocity(transform.position, hoopTarget.position, arcHeight);
            velocity *= powerMultiplier;

            photonView.RPC("RPC_ShootArc", RpcTarget.AllBuffered, velocity);
            return;
        }

        photonView.RPC("RPC_Throw", RpcTarget.AllBuffered, direction, shootForce * powerMultiplier, upwardForce * powerMultiplier);
    }

    public void TryPickup(int playerViewID, Transform holdPoint)
    {
        if (isHeld) return;

        GameObject playerObj = PhotonView.Find(playerViewID).gameObject;
        float distance = Vector3.Distance(playerObj.transform.position, transform.position);

        if (distance <= pickupDistance)
        {
            photonView.RequestOwnership();
            photonView.RPC("RPC_Pickup", RpcTarget.All, playerViewID);
        }
    }

    [PunRPC]
    private void RPC_Pickup(int playerViewID)
    {
        PhotonView playerView = PhotonView.Find(playerViewID);
        if (playerView == null) return;

        Transform hold = playerView.transform.Find("HoldPoint");
        if (hold == null) return;

        isHeld = true;
        holderViewID = playerViewID;
        currentHoldPoint = hold;

        rb.isKinematic = true;
        rb.useGravity = false;
    }

    private Vector3 CalculateArcVelocity(Vector3 start, Vector3 target, float height)
    {
        float gravity = Mathf.Abs(Physics.gravity.y);

        Vector3 displacement = target - start;
        Vector3 displacementXZ = new Vector3(displacement.x, 0, displacement.z);

        float verticalDistance = displacement.y;

        float timeUp = Mathf.Sqrt(2 * height / gravity);
        float timeDown = Mathf.Sqrt(2 * Mathf.Max(0.1f, height - verticalDistance) / gravity);
        float totalTime = timeUp + timeDown;

        Vector3 velocityY = Vector3.up * Mathf.Sqrt(2 * gravity * height);
        Vector3 velocityXZ = displacementXZ / totalTime;

        return velocityXZ + velocityY;
    }

    public float shotArcHeight = 2.5f;

    // public void TryShoot(int playerViewID, Vector3 direction)
    // {
    //     if (!isHeld || holderViewID != playerViewID) return;

    //     if (hoopTarget != null)
    //     {
    //         float distanceToHoop = Vector3.Distance(transform.position, hoopTarget.position);

    //         lastShotPoints = distanceToHoop >= threePointDistance ? 3 : 2;

    //         photonView.RPC("RPC_SetLastShotPoints", RpcTarget.AllBuffered, lastShotPoints);

    //         // farther shot = higher arc
    //         float arcHeight = Mathf.Clamp(distanceToHoop * 0.7f, 3.5f, 7f);

    //         Vector3 velocity = CalculateArcVelocity(transform.position, hoopTarget.position, arcHeight);

    //         photonView.RPC("RPC_ShootArc", RpcTarget.AllBuffered, velocity);
    //         return;
    //     }

    //     photonView.RPC("RPC_Throw", RpcTarget.AllBuffered, direction, shootForce, upwardForce);
    // }

    public void TryPass(int playerViewID, Vector3 passerPosition)
    {
        if (!isHeld || holderViewID != playerViewID) return;

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        Transform nearestPlayer = null;
        float nearestDistance = Mathf.Infinity;

        foreach (GameObject player in players)
        {
            PhotonView pv = player.GetComponent<PhotonView>();
            if (pv == null || pv.ViewID == playerViewID) continue;

            float distance = Vector3.Distance(passerPosition, player.transform.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestPlayer = player.transform;
            }
        }

        if (nearestPlayer != null)
        {
            Vector3 passDirection = (nearestPlayer.position + Vector3.up - transform.position).normalized;
            photonView.RPC("RPC_Throw", RpcTarget.All, passDirection, passForce, 2f);
        }
    }

    [PunRPC]
    private void RPC_Throw(Vector3 direction, float forwardForce, float upForce)
    {
        isHeld = false;
        holderViewID = -1;
        currentHoldPoint = null;

        rb.isKinematic = false;
        rb.useGravity = true;

        if (!photonView.IsMine) return;

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Vector3 finalForce = direction.normalized * forwardForce + Vector3.up * upForce;
        rb.AddForce(finalForce, ForceMode.Impulse);
    }
    
    [PunRPC]
    private void RPC_SetLastShotPoints(int points)
    {
        lastShotPoints = points;
    }

    public int GetLastShotPoints()
    {
        return lastShotPoints;
    }

    public void ResetBall(Vector3 resetPosition)
    {
        photonView.RPC("RPC_ResetBall", RpcTarget.All, resetPosition);
    }

    [PunRPC]
    private void RPC_ResetBall(Vector3 resetPosition)
    {
        isHeld = false;
        holderViewID = -1;
        currentHoldPoint = null;

        rb.isKinematic = false;
        rb.useGravity = true;

        if (!photonView.IsMine) return;

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = resetPosition;
    }

    [PunRPC]
    private void RPC_ShootArc(Vector3 velocity)
    {
        isHeld = false;
        holderViewID = -1;
        currentHoldPoint = null;

        rb.isKinematic = false;
        rb.useGravity = true;

        if (!photonView.IsMine) return;

        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.velocity = velocity;
    }

    private void OnDrawGizmos()
    {
        if (hoopTarget == null)
        {
            GameObject target = GameObject.Find("HoopTarget");
            if (target != null)
                hoopTarget = target.transform;
        }

        if (hoopTarget == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            new Vector3(hoopTarget.position.x, 0, hoopTarget.position.z),
            threePointDistance
        );
    }
}