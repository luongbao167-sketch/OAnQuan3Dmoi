using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class OAnQuan3D : MonoBehaviour
{
    private const string SaveContinueKey = "OAnQuan3D_ContinueSave_v1";
    private const string SaveLeaderboardKey = "OAnQuan3D_Leaderboard_v1";

    [Serializable]
    private class ContinueSaveData
    {
        public int[] boardCount = new int[12];
        public bool[] hasQuan = new bool[12];
        public int[] score = new int[2];
        public int currentPlayer;
        public string statusText;
    }

    [Serializable]
    private class LeaderboardEntry
    {
        public string winnerLabel;
        public int score;
        public string dateText;
    }

    [Serializable]
    private class LeaderboardData
    {
        public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
    }

    [Header("Visual & Layout")]
    public float cellSpacing = 1.65f;
    public float stepDelay = 0.16f;
    public Color boardWoodColor = new Color(0.28f, 0.15f, 0.07f);
    public Color cellFloorColor = new Color(0.86f, 0.78f, 0.62f);
    public Color quanBorderColor = new Color(0.75f, 0.22f, 0.14f);
    public Color danBorderColor = new Color(0.45f, 0.27f, 0.12f);
    public Color highlightColor = new Color(1f, 0.85f, 0.25f);
    public Color danStoneColor = new Color(0.92f, 0.90f, 0.85f);
    public Color quanStoneColor = new Color(0.15f, 0.65f, 0.58f);

    [Header("Backdrop Plane")]
    public bool alignToStaticBoardSet = true;
    public Texture2D backdropTexture;
    public Material backdropMaterial;
    public Color backdropTint = Color.white;
    public float backdropPaddingX = 25f;
    public float backdropPaddingZ = 18f;
    public float backdropLocalY = -0.35f;
    public bool backdropFlipX = true;
    public bool backdropFlipV = true;
    public Vector2 backdropTiling = new Vector2(1f, 1f);
    public Vector2 backdropOffset = new Vector2(0f, 0f);

    [Header("Camera Framing")]
    public bool syncMainCamera = true;
    public float camHeight = 10f;
    public float camPitch = 84f;
    public float camFocusOffsetX = 0.9f;
    public float camFocusOffsetZ = 0f;

    [Header("Title & Menu")]
    public string gameTitle = "Ô ĂN QUAN";
    public bool showMainMenuOnStart = true;

    [Header("Hand Visual (Optional)")]
    public OAnQuanHand3D handController;

    [Header("Audio (Optional)")]
    public AudioSource audioSource;
    public AudioClip dropStoneClip;
    public AudioClip captureClip;
    public AudioClip winClip;

    // 12 ô theo vòng:
    // 0: Quan Trái | 1..5: Dân P1 (trái -> phải) | 6: Quan Phải | 7..11: Dân P2 (phải -> trái)
    private int[] boardCount = new int[12];
    private bool[] hasQuan = new bool[12];
    private int[] score = new int[2]; // score[0] = P1, score[1] = P2

    private Vector3[] cellCenters = new Vector3[12];
    private GameObject[] cellHitboxes = new GameObject[12];
    private Renderer[] cellRenderers = new Renderer[12];
    private Color[] cellBaseColors = new Color[12];
    private List<GameObject>[] stoneObjects = new List<GameObject>[12];

    private int currentPlayer = 0; // 0 = P1 (ô 1..5), 1 = P2 (ô 7..11)
    private int? selectedCell = null;
    private int? hoveredCell = null;
    private Vector2 pointerScreenPos = Vector2.zero;
    private bool isBusy = false;
    private bool isGameOver = false;
    private bool isInMainMenu = false;
    private bool isLeaderboardOpen = false;
    private string statusText = "Lượt Người chơi 1";

    private GameObject boardRoot;
    private GameObject stonesRoot;
    private Vector3 boardOriginPos;
    private List<LeaderboardEntry> leaderboard = new List<LeaderboardEntry>();

    void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        }

        GameObject staticBoardSet = GameObject.Find("OAnQuan_BoardSet");
        boardOriginPos = (alignToStaticBoardSet && staticBoardSet != null)
            ? staticBoardSet.transform.position
            : transform.position;

        // Tắt các object bàn/tay/plane tĩnh đặt sẵn trên Scene để không chồng hình
        string[] staticNames = { "OAnQuan_BoardSet", "OAnQuan_Arm", "Hand3D_Seamless", "Plane" };
        foreach (string objName in staticNames)
        {
            GameObject found = GameObject.Find(objName);
            if (found != null && found.transform.parent == null)
            {
                found.SetActive(false);
            }
        }

        if (handController == null)
        {
            handController = GetComponentInChildren<OAnQuanHand3D>();
            if (handController == null) handController = FindAnyObjectByType<OAnQuanHand3D>();
        }

        for (int i = 0; i < 12; i++)
        {
            stoneObjects[i] = new List<GameObject>();
        }

        LoadLeaderboard();
        BuildBoardVisuals();
        ApplyCameraFraming();
        ResetGame(clearSavedContinue: false);

        isInMainMenu = showMainMenuOnStart;
        isLeaderboardOpen = false;
    }

    public void StartNewGame()
    {
        isInMainMenu = false;
        isLeaderboardOpen = false;
        ResetGame(clearSavedContinue: true);
    }

    public void ContinueSavedGame()
    {
        if (!HasSavedGame()) return;

        string json = PlayerPrefs.GetString(SaveContinueKey, "");
        ContinueSaveData data = JsonUtility.FromJson<ContinueSaveData>(json);
        if (data == null || data.boardCount == null || data.boardCount.Length != 12) return;

        StopAllCoroutines();
        isBusy = false;
        isGameOver = false;
        selectedCell = null;
        hoveredCell = null;
        isInMainMenu = false;
        isLeaderboardOpen = false;

        Array.Copy(data.boardCount, boardCount, 12);
        if (data.hasQuan != null && data.hasQuan.Length == 12)
            Array.Copy(data.hasQuan, hasQuan, 12);
        if (data.score != null && data.score.Length == 2)
            Array.Copy(data.score, score, 2);

        currentPlayer = Mathf.Clamp(data.currentPlayer, 0, 1);
        statusText = string.IsNullOrEmpty(data.statusText)
            ? $"Lượt Người chơi {currentPlayer + 1}"
            : data.statusText;

        RefreshAllStones();
        UpdateAllCellColors();
        if (handController != null)
        {
            handController.SetPlayerSide(currentPlayer, instant: true);
        }
    }

    public void OpenMainMenu()
    {
        StopAllCoroutines();
        isBusy = false;
        selectedCell = null;
        hoveredCell = null;
        UpdateAllCellColors();

        if (!isGameOver)
        {
            SaveContinueState();
        }

        isLeaderboardOpen = false;
        isInMainMenu = true;
    }

    public void ToggleLeaderboard(bool open)
    {
        LoadLeaderboard();
        isLeaderboardOpen = open;
    }

    public bool HasSavedGame()
    {
        return PlayerPrefs.HasKey(SaveContinueKey) && !string.IsNullOrEmpty(PlayerPrefs.GetString(SaveContinueKey, ""));
    }

    void SaveContinueState()
    {
        ContinueSaveData data = new ContinueSaveData
        {
            currentPlayer = currentPlayer,
            statusText = statusText
        };
        Array.Copy(boardCount, data.boardCount, 12);
        Array.Copy(hasQuan, data.hasQuan, 12);
        Array.Copy(score, data.score, 2);

        PlayerPrefs.SetString(SaveContinueKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    void ClearContinueState()
    {
        if (PlayerPrefs.HasKey(SaveContinueKey))
        {
            PlayerPrefs.DeleteKey(SaveContinueKey);
            PlayerPrefs.Save();
        }
    }

    void LoadLeaderboard()
    {
        leaderboard.Clear();
        string json = PlayerPrefs.GetString(SaveLeaderboardKey, "");
        if (string.IsNullOrEmpty(json)) return;

        LeaderboardData data = JsonUtility.FromJson<LeaderboardData>(json);
        if (data != null && data.entries != null)
        {
            leaderboard.AddRange(data.entries);
        }
    }

    void RecordMatchToLeaderboard()
    {
        LoadLeaderboard();

        string winnerLabel;
        int topScore;
        if (score[0] > score[1])
        {
            winnerLabel = "Người chơi 1";
            topScore = score[0];
        }
        else if (score[1] > score[0])
        {
            winnerLabel = "Người chơi 2";
            topScore = score[1];
        }
        else
        {
            winnerLabel = "Hòa (P1 - P2)";
            topScore = score[0];
        }

        leaderboard.Add(new LeaderboardEntry
        {
            winnerLabel = winnerLabel,
            score = topScore,
            dateText = DateTime.Now.ToString("dd/MM HH:mm")
        });

        leaderboard.Sort((a, b) => b.score.CompareTo(a.score));
        if (leaderboard.Count > 10)
        {
            leaderboard.RemoveRange(10, leaderboard.Count - 10);
        }

        LeaderboardData wrapper = new LeaderboardData { entries = leaderboard };
        PlayerPrefs.SetString(SaveLeaderboardKey, JsonUtility.ToJson(wrapper));
        PlayerPrefs.Save();
    }

    public void ApplyCameraFraming()
    {
        if (!syncMainCamera) return;

        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        if (cam == null) return;

        // Tắt script camera rời nếu đang gắn trên Main Camera để tránh đè nhau
        OAnQuanCamera3D extCam = cam.GetComponent<OAnQuanCamera3D>();
        if (extCam != null) extCam.enabled = false;

        Vector3 focusPoint = boardOriginPos + new Vector3(camFocusOffsetX, 0f, camFocusOffsetZ);
        float pitchRad = camPitch * Mathf.Deg2Rad;
        float backZ = -Mathf.Cos(pitchRad) * camHeight;
        float upY = Mathf.Sin(pitchRad) * camHeight;

        cam.transform.position = focusPoint + new Vector3(0f, upY, backZ);
        cam.transform.rotation = Quaternion.Euler(camPitch, 0f, 0f);
    }

    public void ResetGame()
    {
        ResetGame(clearSavedContinue: true);
    }

    public void ResetGame(bool clearSavedContinue)
    {
        StopAllCoroutines();
        isBusy = false;
        isGameOver = false;
        selectedCell = null;
        hoveredCell = null;
        currentPlayer = 0;
        score[0] = 0;
        score[1] = 0;

        if (clearSavedContinue)
        {
            ClearContinueState();
        }

        for (int i = 0; i < 12; i++)
        {
            if (i == 0 || i == 6)
            {
                boardCount[i] = 1; // 1 viên Quan lớn (= 10 điểm khi ăn)
                hasQuan[i] = true;
            }
            else
            {
                boardCount[i] = 5; // 5 viên Dân (= 1 điểm/viên)
                hasQuan[i] = false;
            }
        }

        RefreshAllStones();
        UpdateAllCellColors();
        if (handController != null)
        {
            handController.SetPlayerSide(0, instant: true);
        }
        statusText = "Lượt Người chơi 1";
    }

    void BuildBoardVisuals()
    {
        if (boardRoot != null) Destroy(boardRoot);
        boardRoot = new GameObject("OAnQuan_Board");
        boardRoot.transform.SetParent(transform, false);
        boardRoot.transform.position = boardOriginPos;

        if (stonesRoot != null) Destroy(stonesRoot);
        stonesRoot = new GameObject("OAnQuan_Stones");
        stonesRoot.transform.SetParent(transform, false);
        stonesRoot.transform.position = boardOriginPos;

        float rowZ = 1.05f;
        float xStart = -2f * cellSpacing;

        float boardWidth = cellSpacing * 7.6f;
        float boardDepth = cellSpacing * 2.35f;
        float rimThickness = 0.16f;
        float rimHeight = 0.22f;

        // Mặt nền ảnh phía dưới bàn cờ (Plane mặc định rộng 10x10 nên chia 10f)
        GameObject bgPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        bgPlane.name = "BoardBackdropPlane";
        bgPlane.transform.SetParent(boardRoot.transform, false);
        bgPlane.transform.localPosition = new Vector3(0f, backdropLocalY, 0f);
        bgPlane.transform.localRotation = Quaternion.identity;
        bgPlane.transform.localScale = new Vector3(
            (boardWidth + backdropPaddingX) / 10f,
            1f,
            (boardDepth + backdropPaddingZ) / 10f
        );

        Collider planeCol = bgPlane.GetComponent<Collider>();
        if (planeCol != null) Destroy(planeCol);

        Renderer bgRenderer = bgPlane.GetComponent<Renderer>();
        if (bgRenderer != null)
        {
            if (backdropMaterial != null)
            {
                bgRenderer.material = new Material(backdropMaterial);
            }
            else if (bgRenderer.material != null)
            {
                bgRenderer.material = new Material(bgRenderer.material);
            }

            if (backdropTexture != null)
            {
                if (bgRenderer.material.HasProperty("_BaseMap"))
                    bgRenderer.material.SetTexture("_BaseMap", backdropTexture);
                if (bgRenderer.material.HasProperty("_MainTex"))
                    bgRenderer.material.SetTexture("_MainTex", backdropTexture);
            }

            if (bgRenderer.material.HasProperty("_BaseColor"))
                bgRenderer.material.SetColor("_BaseColor", backdropTint);
            else if (bgRenderer.material.HasProperty("_Color"))
                bgRenderer.material.color = backdropTint;

            float scaleX = backdropFlipX ? -backdropTiling.x : backdropTiling.x;
            float scaleY = backdropFlipV ? -backdropTiling.y : backdropTiling.y;
            float offsetX = backdropFlipX ? (1f + backdropOffset.x) : backdropOffset.x;
            float offsetY = backdropFlipV ? (1f + backdropOffset.y) : backdropOffset.y;

            bgRenderer.material.mainTextureScale = new Vector2(scaleX, scaleY);
            bgRenderer.material.mainTextureOffset = new Vector2(offsetX, offsetY);
        }

        // Mặt đáy bàn gỗ (nổi cao hơn mặt nền Plane)
        GameObject baseTable = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseTable.name = "BoardBase";
        baseTable.transform.SetParent(boardRoot.transform, false);
        baseTable.transform.localPosition = new Vector3(0f, -0.14f, 0f);
        baseTable.transform.localScale = new Vector3(boardWidth, 0.22f, boardDepth);
        baseTable.GetComponent<Renderer>().material.color = boardWoodColor;

        // 4 thanh viền khung bao quanh mép bàn gỗ
        Color rimColor = boardWoodColor * 0.72f;
        CreateBoardRim("Rim_Top", new Vector3(0f, -0.04f, boardDepth * 0.5f - rimThickness * 0.5f),
            new Vector3(boardWidth, rimHeight, rimThickness), rimColor);
        CreateBoardRim("Rim_Bottom", new Vector3(0f, -0.04f, -boardDepth * 0.5f + rimThickness * 0.5f),
            new Vector3(boardWidth, rimHeight, rimThickness), rimColor);
        CreateBoardRim("Rim_Left", new Vector3(-boardWidth * 0.5f + rimThickness * 0.5f, -0.04f, 0f),
            new Vector3(rimThickness, rimHeight, boardDepth - rimThickness * 2f), rimColor);
        CreateBoardRim("Rim_Right", new Vector3(boardWidth * 0.5f - rimThickness * 0.5f, -0.04f, 0f),
            new Vector3(rimThickness, rimHeight, boardDepth - rimThickness * 2f), rimColor);

        // Tính tâm 12 ô theo gốc bàn cờ
        for (int i = 1; i <= 5; i++)
        {
            float x = xStart + (i - 1) * cellSpacing;
            cellCenters[i] = boardOriginPos + new Vector3(x, 0f, -rowZ); // Hàng dưới (P1)
        }
        for (int i = 7; i <= 11; i++)
        {
            int idxFromLeft = 11 - i; // 7 ở phải (xStart + 4*spacing), 11 ở trái (xStart)
            float x = xStart + idxFromLeft * cellSpacing;
            cellCenters[i] = boardOriginPos + new Vector3(x, 0f, rowZ);  // Hàng trên (P2)
        }
        cellCenters[0] = boardOriginPos + new Vector3(xStart - cellSpacing * 0.95f, 0f, 0f); // Quan trái
        cellCenters[6] = boardOriginPos + new Vector3(xStart + cellSpacing * 4.95f, 0f, 0f); // Quan phải

        // Tạo hình từng ô + viền 4 cạnh + vùng click (BoxCollider)
        for (int i = 0; i < 12; i++)
        {
            bool isQuan = (i == 0 || i == 6);
            Vector3 center = cellCenters[i];

            GameObject cellObj = new GameObject($"Cell_{i}_{(isQuan ? "Quan" : "Dan")}");
            cellObj.transform.SetParent(boardRoot.transform);
            cellObj.transform.position = center;

            float w = isQuan ? cellSpacing * 1.15f : cellSpacing * 0.92f;
            float d = isQuan ? cellSpacing * 1.45f : cellSpacing * 0.92f;

            // Mặt ô
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(cellObj.transform, false);
            floor.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            floor.transform.localScale = new Vector3(w, 0.04f, d);

            Renderer rend = floor.GetComponent<Renderer>();
            Color baseCol = isQuan ? new Color(0.84f, 0.68f, 0.46f) : cellFloorColor;
            rend.material.color = baseCol;
            cellRenderers[i] = rend;
            cellBaseColors[i] = baseCol;

            // 4 thanh viền bao quanh từng ô
            Color borderCol = isQuan ? quanBorderColor : danBorderColor;
            float bThick = 0.07f;
            float bHeight = 0.08f;

            CreateCellWall(cellObj.transform, "Border_N", new Vector3(0f, 0.04f, d * 0.5f - bThick * 0.5f),
                new Vector3(w, bHeight, bThick), borderCol);
            CreateCellWall(cellObj.transform, "Border_S", new Vector3(0f, 0.04f, -d * 0.5f + bThick * 0.5f),
                new Vector3(w, bHeight, bThick), borderCol);
            CreateCellWall(cellObj.transform, "Border_W", new Vector3(-w * 0.5f + bThick * 0.5f, 0.04f, 0f),
                new Vector3(bThick, bHeight, d - bThick * 2f), borderCol);
            CreateCellWall(cellObj.transform, "Border_E", new Vector3(w * 0.5f - bThick * 0.5f, 0.04f, 0f),
                new Vector3(bThick, bHeight, d - bThick * 2f), borderCol);

            // Collider để Raycast click & hover
            BoxCollider col = cellObj.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.15f, 0f);
            col.size = new Vector3(w, 0.35f, d);
            cellHitboxes[i] = cellObj;
        }
    }

    void CreateBoardRim(string objName, Vector3 localPos, Vector3 scale, Color col)
    {
        GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rim.name = objName;
        rim.transform.SetParent(boardRoot.transform, false);
        rim.transform.localPosition = localPos;
        rim.transform.localScale = scale;
        rim.GetComponent<Renderer>().material.color = col;
    }

    void CreateCellWall(Transform parent, string objName, Vector3 localPos, Vector3 scale, Color col)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = objName;
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = localPos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().material.color = col;
    }

    void Update()
    {
        hoveredCell = null;

        if (isInMainMenu || isLeaderboardOpen) return;

        if (Mouse.current != null && Camera.main != null)
        {
            pointerScreenPos = Mouse.current.position.ReadValue();
            Ray hoverRay = Camera.main.ScreenPointToRay(pointerScreenPos);
            if (Physics.Raycast(hoverRay, out RaycastHit hoverHit))
            {
                int idx = GetCellIndex(hoverHit.collider.gameObject);
                if (idx != -1)
                {
                    hoveredCell = idx;
                }
            }
        }

        if (isBusy || isGameOver) return;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (hoveredCell.HasValue && IsPlayerDanCell(currentPlayer, hoveredCell.Value))
            {
                int clickedIndex = hoveredCell.Value;
                if (boardCount[clickedIndex] > 0)
                {
                    selectedCell = clickedIndex;
                    UpdateAllCellColors();
                    statusText = $"Người chơi {currentPlayer + 1} đang chọn hướng rải...";
                }
                else
                {
                    statusText = "Ô này đang trống, chọn ô khác đi m!";
                }
            }
        }
    }

    int GetCellIndex(GameObject obj)
    {
        for (int i = 0; i < 12; i++)
        {
            if (cellHitboxes[i] == obj || obj.transform.IsChildOf(cellHitboxes[i].transform))
                return i;
        }
        return -1;
    }

    bool IsPlayerDanCell(int player, int index)
    {
        if (player == 0) return index >= 1 && index <= 5;
        return index >= 7 && index <= 11;
    }

    // direction: +1 (ngược chiều kim đồng hồ: 0 -> 1 -> ... -> 11), -1 (cùng chiều kim đồng hồ)
    public void ChooseDirectionAndSpread(int direction)
    {
        if (isBusy || isGameOver || selectedCell == null) return;

        int startCell = selectedCell.Value;
        selectedCell = null;
        UpdateAllCellColors();
        StartCoroutine(SpreadRoutine(startCell, direction));
    }

    IEnumerator SpreadRoutine(int currentIdx, int direction)
    {
        isBusy = true;
        statusText = $"Người chơi {currentPlayer + 1} đang rải...";

        if (handController != null)
        {
            handController.SetPlayerSide(currentPlayer, instant: false);
            yield return new WaitForSeconds(0.12f);
        }

        while (true)
        {
            int hand = boardCount[currentIdx];
            if (hand <= 0) break;

            if (handController != null)
            {
                yield return StartCoroutine(handController.PickAt(cellCenters[currentIdx], hand, stepDelay * 1.25f));
            }

            // Bốc hết quân ở ô hiện tại lên tay
            boardCount[currentIdx] = 0;
            RefreshCellStones(currentIdx);
            StartCoroutine(FlashCell(currentIdx, stepDelay * 0.8f));

            int hopStepIdx = currentIdx;
            while (hand > 0)
            {
                int nextStepIdx = (hopStepIdx + direction + 12) % 12;
                int remainingAfterDrop = hand - 1;

                if (handController != null)
                {
                    yield return StartCoroutine(handController.MoveToDrop(cellCenters[nextStepIdx], remainingAfterDrop, stepDelay * 0.85f));
                }

                Vector3 startPos = (handController != null)
                    ? handController.GetPalmDropWorldPosition()
                    : (cellCenters[hopStepIdx] + new Vector3(0f, 0.25f, 0f));
                Vector3 endPos = GetStoneSlotPosition(nextStepIdx, boardCount[nextStepIdx], false);

                // Viên sỏi bay parabol từ lòng bàn tay xuống ô tiếp theo
                yield return StartCoroutine(AnimateStoneHop(startPos, endPos, false, stepDelay));

                boardCount[nextStepIdx]++;
                hand = remainingAfterDrop;
                RefreshCellStones(nextStepIdx);
                StartCoroutine(FlashCell(nextStepIdx, stepDelay * 0.7f));
                PlayClip(dropStoneClip);

                hopStepIdx = nextStepIdx;
            }

            currentIdx = hopStepIdx;
            int nextIdx = (currentIdx + direction + 12) % 12;

            // Nếu ô kế tiếp có quân (không phải ô Quan): tiếp tục bốc rải tiếp (không báo trước)
            if (!hasQuan[nextIdx] && boardCount[nextIdx] > 0)
            {
                currentIdx = nextIdx;
                yield return new WaitForSeconds(stepDelay);
                continue;
            }

            // Nếu ô kế tiếp trống -> kiểm tra ăn quân ở ô sau đó
            if (boardCount[nextIdx] == 0)
            {
                while (true)
                {
                    int targetIdx = (nextIdx + direction + 12) % 12;
                    int afterTargetIdx = (targetIdx + direction + 12) % 12;

                    if (boardCount[targetIdx] > 0)
                    {
                        int gained = CalculateCellPoints(targetIdx);
                        if (handController != null)
                        {
                            yield return StartCoroutine(handController.PickAt(cellCenters[targetIdx], gained, stepDelay * 1.25f));
                        }

                        score[currentPlayer] += gained;
                        boardCount[targetIdx] = 0;
                        hasQuan[targetIdx] = false;
                        RefreshCellStones(targetIdx);
                        StartCoroutine(FlashCell(targetIdx, stepDelay * 1.4f));
                        PlayClip(captureClip);
                        statusText = $"Người chơi {currentPlayer + 1} ăn được +{gained} điểm!";
                        yield return new WaitForSeconds(stepDelay * 1.5f);

                        // Kiểm tra ăn liên tiếp: nếu ô sau ô vừa ăn cũng trống và ô kế tiếp nữa có quân
                        if (boardCount[afterTargetIdx] == 0)
                        {
                            nextIdx = afterTargetIdx;
                            continue;
                        }
                    }
                    break;
                }
            }

            break;
        }

        if (handController != null)
        {
            yield return StartCoroutine(handController.Rest(currentPlayer, stepDelay * 1.2f));
        }

        // Kiểm tra điều kiện kết thúc: cả 2 ô Quan (0 và 6) hết quân
        if (boardCount[0] == 0 && boardCount[6] == 0)
        {
            FinishGame();
            yield break;
        }

        // Đổi lượt và kiểm tra người chơi tiếp theo có hết dân không
        currentPlayer = 1 - currentPlayer;
        if (handController != null)
        {
            handController.SetPlayerSide(currentPlayer, instant: false);
            yield return new WaitForSeconds(0.12f);
        }
        yield return StartCoroutine(CheckAndRefillEmptySide(currentPlayer));

        isBusy = false;
        statusText = $"Lượt Người chơi {currentPlayer + 1}";
        SaveContinueState();
    }

    IEnumerator CheckAndRefillEmptySide(int player)
    {
        int totalDan = 0;
        for (int i = 0; i < 12; i++)
        {
            if (IsPlayerDanCell(player, i)) totalDan += boardCount[i];
        }

        if (totalDan == 0)
        {
            if (score[player] >= 5)
            {
                score[player] -= 5;
            }
            else
            {
                score[player] = Mathf.Max(0, score[player] - 5);
            }

            for (int i = 0; i < 12; i++)
            {
                if (IsPlayerDanCell(player, i))
                {
                    boardCount[i] = 1;
                    RefreshCellStones(i);
                }
            }
            statusText = $"Hết dân! Người chơi {player + 1} rải lại 5 quân.";
            yield return new WaitForSeconds(stepDelay * 2f);
        }
    }

    int CalculateCellPoints(int cellIdx)
    {
        if (hasQuan[cellIdx])
        {
            int extraDan = Mathf.Max(0, boardCount[cellIdx] - 1);
            return 10 + extraDan;
        }
        return boardCount[cellIdx];
    }

    void FinishGame()
    {
        for (int i = 1; i <= 5; i++)
        {
            score[0] += boardCount[i];
            boardCount[i] = 0;
            RefreshCellStones(i);
        }
        for (int i = 7; i <= 11; i++)
        {
            score[1] += boardCount[i];
            boardCount[i] = 0;
            RefreshCellStones(i);
        }

        isGameOver = true;
        isBusy = false;
        PlayClip(winClip);

        if (score[0] > score[1])
            statusText = $"HẾT VÁN! Người chơi 1 THẮNG ({score[0]} - {score[1]})";
        else if (score[1] > score[0])
            statusText = $"HẾT VÁN! Người chơi 2 THẮNG ({score[1]} - {score[0]})";
        else
            statusText = $"HẾT VÁN! HÒA ({score[0]} - {score[1]})";

        ClearContinueState();
        RecordMatchToLeaderboard();
    }

    void RefreshAllStones()
    {
        for (int i = 0; i < 12; i++) RefreshCellStones(i);
    }

    void RefreshCellStones(int cellIdx)
    {
        foreach (GameObject go in stoneObjects[cellIdx])
        {
            if (go != null) Destroy(go);
        }
        stoneObjects[cellIdx].Clear();

        int count = boardCount[cellIdx];
        if (count <= 0) return;

        for (int k = 0; k < count; k++)
        {
            bool isBigQuanStone = hasQuan[cellIdx] && (k == 0);
            Vector3 pos = GetStoneSlotPosition(cellIdx, k, isBigQuanStone);
            GameObject stone = CreateSingleStoneObject(cellIdx, k, isBigQuanStone, pos);
            stoneObjects[cellIdx].Add(stone);
        }
    }

    Vector3 GetStoneSlotPosition(int cellIdx, int indexInCell, bool isBigQuanStone)
    {
        UnityEngine.Random.InitState(cellIdx * 97 + indexInCell * 31 + (isBigQuanStone ? 7 : 3));
        Vector3 center = cellCenters[cellIdx];

        float radiusSpread = isBigQuanStone ? 0.08f : 0.32f;
        float ox = UnityEngine.Random.Range(-radiusSpread, radiusSpread);
        float oz = UnityEngine.Random.Range(-radiusSpread, radiusSpread);
        float layerY = 0.11f + (indexInCell / 6) * 0.14f;

        return center + new Vector3(ox, layerY, oz);
    }

    GameObject CreateSingleStoneObject(int cellIdx, int indexInCell, bool isBigQuanStone, Vector3 spawnPos)
    {
        UnityEngine.Random.InitState(cellIdx * 97 + indexInCell * 31 + 19);
        GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        stone.name = isBigQuanStone ? $"QuanStone_{cellIdx}" : $"DanStone_{cellIdx}_{indexInCell}";
        stone.transform.SetParent(stonesRoot.transform);

        stone.transform.position = spawnPos;
        stone.transform.localScale = isBigQuanStone
            ? new Vector3(0.55f, 0.24f, 0.45f)
            : new Vector3(0.32f, 0.16f, 0.28f);
        stone.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

        Collider col = stone.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        stone.GetComponent<Renderer>().material.color = isBigQuanStone ? quanStoneColor : danStoneColor;
        return stone;
    }

    IEnumerator AnimateStoneHop(Vector3 fromPos, Vector3 toPos, bool isBigQuanStone, float duration)
    {
        GameObject flyingStone = CreateSingleStoneObject(99, 0, isBigQuanStone, fromPos);
        float elapsed = 0f;
        float arcHeight = isBigQuanStone ? 0.85f : 0.65f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easeT = 1f - Mathf.Pow(1f - t, 2f);

            Vector3 pos = Vector3.Lerp(fromPos, toPos, easeT);
            pos.y += 4f * t * (1f - t) * arcHeight;

            flyingStone.transform.position = pos;
            flyingStone.transform.Rotate(Vector3.up * (420f * Time.deltaTime), Space.World);
            yield return null;
        }

        Destroy(flyingStone);
    }

    IEnumerator FlashCell(int cellIdx, float duration)
    {
        if (cellRenderers[cellIdx] == null) yield break;
        if (selectedCell == cellIdx) yield break;

        cellRenderers[cellIdx].material.color = highlightColor;
        yield return new WaitForSeconds(duration);

        if (cellRenderers[cellIdx] != null && selectedCell != cellIdx)
        {
            cellRenderers[cellIdx].material.color = cellBaseColors[cellIdx];
        }
    }

    void UpdateAllCellColors()
    {
        for (int i = 0; i < 12; i++)
        {
            if (cellRenderers[i] != null)
            {
                cellRenderers[i].material.color = (selectedCell == i) ? highlightColor : cellBaseColors[i];
            }
        }
    }

    string FormatCellHoverLabel(int idx)
    {
        int count = boardCount[idx];
        if (hasQuan[idx] && count > 0)
        {
            int extra = Mathf.Max(0, count - 1);
            return extra > 0 ? $"Quan + {extra} sỏi" : "1 Quan";
        }
        return $"{count} sỏi";
    }

    void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    void OnGUI()
    {
        GUIStyle titleStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 15,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter
        };

        GUIStyle bigScoreStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };

        GUIStyle rowLeftStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };

        GUIStyle btnStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold
        };

        // Bảng BXH điểm khi mở từ màn hình chính
        if (isLeaderboardOpen)
        {
            float boxW = 360f;
            float boxH = 380f;
            float boxX = (Screen.width - boxW) * 0.5f;
            float boxY = (Screen.height - boxH) * 0.5f;

            GUI.Box(new Rect(boxX, boxY, boxW, boxH), "BẢNG XẾP HẠNG ĐIỂM", titleStyle);

            if (leaderboard.Count == 0)
            {
                GUI.Label(new Rect(boxX + 16f, boxY + 90f, boxW - 32f, 60f),
                    "Chưa có ván nào kết thúc để ghi điểm.", labelStyle);
            }
            else
            {
                int showCount = Mathf.Min(leaderboard.Count, 8);
                for (int i = 0; i < showCount; i++)
                {
                    LeaderboardEntry item = leaderboard[i];
                    float y = boxY + 38f + i * 32f;
                    GUI.Label(new Rect(boxX + 16f, y, boxW - 32f, 26f),
                        $"#{i + 1}  {item.winnerLabel} — {item.score} điểm ({item.dateText})",
                        rowLeftStyle);
                }
            }

            if (GUI.Button(new Rect(boxX + 95f, boxY + boxH - 48f, boxW - 190f, 34f), "Đóng", btnStyle))
            {
                isLeaderboardOpen = false;
            }
            return;
        }

        // Màn hình mở đầu: Game mới / Tiếp tục / BXH điểm
        if (isInMainMenu)
        {
            float menuW = 310f;
            float menuH = 265f;
            float menuX = (Screen.width - menuW) * 0.5f;
            float menuY = (Screen.height - menuH) * 0.5f;

            GUIStyle headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            GUI.Box(new Rect(menuX, menuY, menuW, menuH), "", titleStyle);
            GUI.Label(new Rect(menuX + 12f, menuY + 18f, menuW - 24f, 38f), gameTitle, headerStyle);

            if (GUI.Button(new Rect(menuX + 36f, menuY + 72f, menuW - 72f, 42f), "Game mới", btnStyle))
            {
                StartNewGame();
            }

            bool prevEnabled = GUI.enabled;
            GUI.enabled = HasSavedGame();
            if (GUI.Button(new Rect(menuX + 36f, menuY + 124f, menuW - 72f, 42f), "Tiếp tục", btnStyle))
            {
                ContinueSavedGame();
            }
            GUI.enabled = prevEnabled;

            if (GUI.Button(new Rect(menuX + 36f, menuY + 176f, menuW - 72f, 42f), "BXH điểm", btnStyle))
            {
                ToggleLeaderboard(true);
            }
            return;
        }

        float panelW = 260f;
        float panelX = Mathf.Max(12f, Screen.width - panelW - 20f);
        float panelY = 20f;

        // Bảng điểm to ở góc trên bên phải
        GUI.Box(new Rect(panelX, panelY, panelW, 218f), "BẢNG ĐIỂM", titleStyle);
        GUI.Label(new Rect(panelX + 10f, panelY + 30f, panelW - 20f, 22f), "P1 (Dưới) - P2 (Trên)", labelStyle);
        GUI.Label(new Rect(panelX + 10f, panelY + 54f, panelW - 20f, 34f), $"{score[0]}   :   {score[1]}", bigScoreStyle);
        GUI.Label(new Rect(panelX + 12f, panelY + 92f, panelW - 24f, 40f), statusText, labelStyle);

        float halfBtnW = (panelW - 30f) * 0.5f;
        if (GUI.Button(new Rect(panelX + 10f, panelY + 140f, halfBtnW, 30f), "Chơi lại", btnStyle))
        {
            ResetGame(clearSavedContinue: true);
        }
        if (GUI.Button(new Rect(panelX + 20f + halfBtnW, panelY + 140f, halfBtnW, 30f), "Menu", btnStyle))
        {
            OpenMainMenu();
        }
        if (GUI.Button(new Rect(panelX + 35f, panelY + 178f, panelW - 70f, 28f), "BXH điểm", btnStyle))
        {
            ToggleLeaderboard(true);
        }

        // Bảng chọn hướng rải đặt ngay dưới bảng điểm
        if (selectedCell != null && !isBusy && !isGameOver)
        {
            float dirBoxY = panelY + 230f;
            GUI.Box(new Rect(panelX, dirBoxY, panelW, 92f), "Chọn hướng rải", titleStyle);

            float halfW = (panelW - 32f) * 0.5f;
            if (GUI.Button(new Rect(panelX + 10f, dirBoxY + 36f, halfW, 40f), "Rải Trái", btnStyle))
            {
                ChooseDirectionAndSpread(-1);
            }
            if (GUI.Button(new Rect(panelX + 22f + halfW, dirBoxY + 36f, halfW, 40f), "Rải Phải", btnStyle))
            {
                ChooseDirectionAndSpread(1);
            }
        }

        // Tooltip nhỏ báo số sỏi khi trỏ chuột vào ô
        if (hoveredCell.HasValue)
        {
            string label = FormatCellHoverLabel(hoveredCell.Value);
            GUIStyle tipStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            float tipW = 135f;
            float tipH = 30f;
            float guiX = Mathf.Clamp(pointerScreenPos.x + 14f, 8f, Screen.width - tipW - 8f);
            float guiY = Mathf.Clamp(Screen.height - pointerScreenPos.y + 14f, 8f, Screen.height - tipH - 8f);
            GUI.Box(new Rect(guiX, guiY, tipW, tipH), label, tipStyle);
        }
    }
}