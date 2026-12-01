using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OAnQuanHand3D : MonoBehaviour
{
    [Header("Prefab & Visual")]
    public bool showHand = true;
    public GameObject armPrefab;
    public Color handColor = new Color(0.90f, 0.70f, 0.54f);
    public Color heldStoneColor = new Color(0.92f, 0.90f, 0.85f);

    [Header("Rest Positions (P1 dưới / P2 trên)")]
    public Vector3 p1RestPos = new Vector3(0f, 1.35f, -2.35f);
    public Vector3 p2RestPos = new Vector3(0f, 1.35f, 2.35f);

    [Range(0f, 1f)] public float gripAmount = 0.3f;

    private Transform handRoot;
    private Transform heldStonesRoot;
    private List<GameObject> heldStones = new List<GameObject>();

    private Mesh handMesh;
    private Vector3[] baseVertices;
    private Vector3[] workingVertices;
    private int activePlayer = 0;

    void Awake()
    {
        if (showHand) BuildArmInstance();
    }

    public void BuildArmInstance()
    {
        if (handRoot != null) Destroy(handRoot.gameObject);

        GameObject rootObj;
        if (armPrefab != null)
        {
            rootObj = Instantiate(armPrefab, transform);
            rootObj.name = "OAnQuan_Arm_Runtime";
        }
        else
        {
            rootObj = new GameObject("OAnQuan_Arm_Runtime");
            rootObj.transform.SetParent(transform);
            MeshFilter mf = rootObj.AddComponent<MeshFilter>();
            MeshRenderer mr = rootObj.AddComponent<MeshRenderer>();
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            m.color = handColor;
            mr.sharedMaterial = m;
        }

        handRoot = rootObj.transform;
        MeshFilter filter = handRoot.GetComponent<MeshFilter>();
        if (filter != null && filter.sharedMesh != null)
        {
            handMesh = Instantiate(filter.sharedMesh);
            filter.mesh = handMesh;
            baseVertices = handMesh.vertices;
            workingVertices = new Vector3[baseVertices.Length];
        }

        GameObject stonesHolder = new GameObject("HeldStones");
        stonesHolder.transform.SetParent(handRoot);
        stonesHolder.transform.localPosition = new Vector3(0f, -0.08f, 0.15f);
        heldStonesRoot = stonesHolder.transform;

        SetPlayerSide(0, instant: true);
    }

    public void SetPlayerSide(int player, bool instant = false)
    {
        activePlayer = player;
        if (handRoot == null) return;

        Quaternion targetRot = (player == 0)
            ? Quaternion.Euler(28f, 0f, 0f)
            : Quaternion.Euler(28f, 180f, 0f);

        if (instant)
        {
            handRoot.rotation = targetRot;
            handRoot.position = GetRestPosition(player);
            ApplyGripPose(0.3f);
        }
        else
        {
            StartCoroutine(RotateToSide(targetRot, 0.2f));
        }
    }

    public Vector3 GetRestPosition(int player)
    {
        return player == 0 ? p1RestPos : p2RestPos;
    }

    IEnumerator RotateToSide(Quaternion targetRot, float duration)
    {
        if (handRoot == null) yield break;
        Quaternion startRot = handRoot.rotation;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            handRoot.rotation = Quaternion.Slerp(startRot, targetRot, Mathf.Clamp01(t / duration));
            yield return null;
        }
        handRoot.rotation = targetRot;
    }

    public void SetHeldStoneCount(int count)
    {
        if (!showHand || heldStonesRoot == null) return;

        foreach (GameObject go in heldStones)
        {
            if (go != null) Destroy(go);
        }
        heldStones.Clear();

        int visualCount = Mathf.Clamp(count, 0, 12);
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material stoneMat = new Material(s);
        stoneMat.color = heldStoneColor;

        for (int i = 0; i < visualCount; i++)
        {
            GameObject st = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            st.name = $"HeldStone_{i}";
            st.transform.SetParent(heldStonesRoot);
            Destroy(st.GetComponent<Collider>());

            float angle = i * 1.15f;
            float r = (i == 0) ? 0f : 0.08f;
            float y = -0.03f - (i / 5) * 0.05f;
            st.transform.localPosition = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
            st.transform.localScale = new Vector3(0.22f, 0.12f, 0.19f);
            st.GetComponent<Renderer>().sharedMaterial = stoneMat;

            heldStones.Add(st);
        }
    }

    public Vector3 GetPalmDropWorldPosition()
    {
        if (heldStonesRoot != null) return heldStonesRoot.position;
        return handRoot != null ? handRoot.position : Vector3.zero;
    }

    public void ApplyGripPose(float grip)
    {
        if (handMesh == null || baseVertices == null) return;
        gripAmount = Mathf.Clamp01(grip);

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 p = baseVertices[i];
            if (p.z > 0.10f)
            {
                float bendFactor = Mathf.Clamp01((p.z - 0.10f) / 0.70f);
                float angle = gripAmount * 50f * bendFactor;
                float rad = angle * Mathf.Deg2Rad;

                float dz = p.z - 0.10f;
                float dy = p.y - 0.04f;

                p.z = 0.10f + dz * Mathf.Cos(rad) - dy * Mathf.Sin(rad);
                p.y = 0.04f + dz * Mathf.Sin(rad) + dy * Mathf.Cos(rad);
            }
            workingVertices[i] = p;
        }

        handMesh.vertices = workingVertices;
        handMesh.RecalculateNormals();
    }

    public IEnumerator PickAt(Vector3 cellCenter, int countInHand, float duration)
    {
        if (!showHand || handRoot == null) yield break;
        float zOffset = (activePlayer == 0) ? -0.35f : 0.35f;
        Vector3 downPos = cellCenter + new Vector3(0f, 0.58f, zOffset);

        yield return MoveSmooth(downPos + Vector3.up * 0.12f, 0.25f, duration * 0.25f, 0.12f);
        yield return MoveSmooth(downPos, 0.92f, duration * 0.35f, 0.05f);
        SetHeldStoneCount(countInHand);
        yield return MoveSmooth(downPos + Vector3.up * 0.38f, 0.78f, duration * 0.40f, 0.1f);
    }

    public IEnumerator MoveToDrop(Vector3 cellCenter, int remainingCount, float duration)
    {
        if (!showHand || handRoot == null) yield break;
        SetHeldStoneCount(remainingCount);
        float zOffset = (activePlayer == 0) ? -0.35f : 0.35f;
        Vector3 dropPos = cellCenter + new Vector3(0f, 0.68f, zOffset);
        yield return MoveSmooth(dropPos, 0.35f, duration, 0.28f);
    }

    public IEnumerator Rest(int player, float duration = 0.25f)
    {
        if (!showHand || handRoot == null) yield break;
        SetHeldStoneCount(0);
        yield return MoveSmooth(GetRestPosition(player), 0.3f, duration, 0.18f);
    }

    IEnumerator MoveSmooth(Vector3 targetPos, float targetGrip, float duration, float arc)
    {
        Vector3 startPos = handRoot.position;
        float startGrip = gripAmount;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / Mathf.Max(0.0001f, duration));
            float ease = 1f - Mathf.Pow(1f - p, 2f);

            Vector3 pos = Vector3.Lerp(startPos, targetPos, ease);
            pos.y += 4f * p * (1f - p) * arc;
            handRoot.position = pos;

            ApplyGripPose(Mathf.Lerp(startGrip, targetGrip, ease));
            yield return null;
        }

        handRoot.position = targetPos;
        ApplyGripPose(targetGrip);
    }
}