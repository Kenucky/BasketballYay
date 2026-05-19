using UnityEngine;

public class Billboard : MonoBehaviour
{
    private Camera cam;

    void LateUpdate()
    {
        if (cam == null)
            cam = Camera.main;

        if (cam != null)
            transform.LookAt(transform.position + cam.transform.forward);
    }
}