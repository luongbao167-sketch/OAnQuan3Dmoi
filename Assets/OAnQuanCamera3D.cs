using UnityEngine;

public class OAnQuanCamera3D : MonoBehaviour
{
    [Header("Target")]
    public Transform targetBoard;
    public Vector3 fallbackTargetPos = new Vector3(5.58f, 0f, 2.89f);

    [Header("Framing")]
    public float height = 14f;
    public float pitch = 85f;
    // Dịch sang phải để chừa chỗ cho BẢNG ĐIỂM bên phải
    public float focusOffsetX = 1.6f;
    public float focusOffsetZ = 0f;
    public bool updateEveryFrame = false;

    void Start()
    {
        if (targetBoard == null)
        {
            GameObject boardObj = GameObject.Find("OAnQuan_Board");
            if (boardObj != null) targetBoard = boardObj.transform;
        }

        ApplyCameraTransform();
    }

    void LateUpdate()
    {
        if (updateEveryFrame)
        {
            ApplyCameraTransform();
        }
    }

    public void ApplyCameraTransform()
    {
        Vector3 center = targetBoard != null ? targetBoard.position : fallbackTargetPos;
        Vector3 focusPoint = center + new Vector3(focusOffsetX, 0f, focusOffsetZ);

        float pitchRad = pitch * Mathf.Deg2Rad;
        float backZ = -Mathf.Cos(pitchRad) * height;
        float upY = Mathf.Sin(pitchRad) * height;

        transform.position = focusPoint + new Vector3(0f, upY, backZ);
        transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
    }
}