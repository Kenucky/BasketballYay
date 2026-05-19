using Photon.Pun;
using UnityEngine;
using TMPro;

public class PlayerController : MonoBehaviourPunCallbacks
{
    public TextMeshPro playerName3D;

    [Header("Movement")]
    public float moveSpeed = 5f;

    private CharacterController controller;
    private Camera playerCamera;
    private Vector3 moveDirection;

    [Header("Basketball")]
    public Transform holdPoint;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        playerCamera = GetComponentInChildren<Camera>();

        if (playerName3D != null)
        {
            playerName3D.text = photonView.Owner.NickName;
        }

        if (!photonView.IsMine)
        {
            if (playerCamera != null)
                playerCamera.gameObject.SetActive(false);
            return;
        }

        if (playerCamera != null)
            playerCamera.tag = "MainCamera";
    }

    private void Update()
    {
        if (!photonView.IsMine) return;

        // Get input
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        // Movement direction
        Vector3 forward = new Vector3(0, 0, vertical);
        Vector3 right = new Vector3(horizontal, 0, 0);

        moveDirection = (forward + right).normalized;

        // Face movement direction
        if (moveDirection.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                15f * Time.deltaTime
            );
        }

        // Apply movement
        controller.Move(moveDirection * moveSpeed * Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.E))
        {
            BasketballController nearbyBall = FindObjectOfType<BasketballController>();
            if (nearbyBall != null)
                nearbyBall.TryPickup(photonView.ViewID, holdPoint);
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            BasketballController ball = FindObjectOfType<BasketballController>();
            if (ball != null)
                ball.StartCharging(photonView.ViewID);
        }

        if (Input.GetKeyUp(KeyCode.Space))
        {
            BasketballController ball = FindObjectOfType<BasketballController>();
            if (ball != null)
                ball.ReleaseShot(photonView.ViewID, transform.forward);
        }

        if (Input.GetKeyDown(KeyCode.F))
        {
            BasketballController ball = FindObjectOfType<BasketballController>();
            if (ball != null)
                ball.TryPass(photonView.ViewID, transform.position);
        }
    }
}