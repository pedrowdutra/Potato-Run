using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class BatonGameManager : MonoBehaviour
{
    [Header("Estado inicial")]
    [SerializeField] private bool playerStartsWithBaton = true;

    [Header("Regras")]
    [SerializeField] private float roundDuration = 60f;
    [SerializeField] private int scoreToWin = 5;
    [SerializeField] private float batonTouchDistance = 0.85f;
    [SerializeField] private float batonForwardOffset = 1f;
    [SerializeField] private float batonHeight = 0.8f;
    [SerializeField] private float transferForwardDot = 0.35f;
    [SerializeField] private float transferCooldown = 2f;
    [SerializeField] private float enemyPickupPauseDuration = 2f;
    [SerializeField] private float npcSpawnDistance = 6f;

    [Header("Objetos")]
    [SerializeField] private GameObject batonObject;

    private PlayerController player;
    private NpcController npc;
    private bool playerHasBaton;
    private float lastTransferTime = -10f;
    private float roundTimer;
    private int playerScore;
    private int enemyScore;
    private bool gameOver;
    private Vector3 initialPlayerPosition;
    private Quaternion initialPlayerRotation;
    private Vector3 initialNpcPosition;
    private Quaternion initialNpcRotation;
    private Renderer batonRenderer;
    private Text scoreText;
    private Text timerText;
    private Text winnerText;
    private Button restartButton;
    private GameObject endPanel;
    private Font uiFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (FindObjectOfType<BatonGameManager>() != null)
        {
            return;
        }

        GameObject managerObject = new GameObject("BatonGameManager");
        managerObject.AddComponent<BatonGameManager>();
    }

    void Start()
    {
        player = FindObjectOfType<PlayerController>();

        if (player == null)
        {
            Debug.LogWarning("BatonGameManager: PlayerController nao encontrado na cena.");
            enabled = false;
            return;
        }

        npc = FindObjectOfType<NpcController>();
        if (npc == null)
        {
            npc = CreateNpc();
        }

        initialPlayerPosition = player.transform.position;
        initialPlayerRotation = player.transform.rotation;
        initialNpcPosition = npc.transform.position;
        initialNpcRotation = npc.transform.rotation;

        npc.Configure(player.transform);
        ResolveBatonObject();
        EnsureHud();
        StartNewMatch();
    }

    void Update()
    {
        if (gameOver || player == null || npc == null)
        {
            return;
        }

        roundTimer -= Time.deltaTime;
        MoveBatonToOwner();
        UpdateHud();

        if (roundTimer <= 0f)
        {
            ExplodeBaton();
            return;
        }

        TryTransferBaton();
    }

    private void StartNewMatch()
    {
        playerScore = 0;
        enemyScore = 0;
        gameOver = false;
        player.SetInputEnabled(true);
        npc.enabled = true;
        npc.SetMovementEnabled(true);

        if (endPanel != null)
        {
            endPanel.SetActive(false);
        }

        StartRound(playerStartsWithBaton);
    }

    private NpcController CreateNpc()
    {
        GameObject npcObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        npcObject.name = "Inimigo";
        npcObject.transform.position = player.transform.position + player.transform.forward * npcSpawnDistance;

        Rigidbody rigidbodyComponent = npcObject.AddComponent<Rigidbody>();
        rigidbodyComponent.useGravity = false;
        rigidbodyComponent.isKinematic = true;
        rigidbodyComponent.constraints = RigidbodyConstraints.FreezeRotation;

        return npcObject.AddComponent<NpcController>();
    }

    private void ResolveBatonObject()
    {
        if (batonObject == null)
        {
            batonObject = GameObject.Find("Bastao");
        }

        if (batonObject == null)
        {
            batonObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        }

        batonObject.name = "Bastao";
        batonObject.SetActive(true);

        Collider batonCollider = batonObject.GetComponent<Collider>();
        if (batonCollider != null)
        {
            batonCollider.enabled = false;
        }

        batonRenderer = batonObject.GetComponent<Renderer>();
        if (batonRenderer != null)
        {
            batonRenderer.material.color = new Color(1f, 0.72f, 0.12f);
        }

        for (int i = 0; i < batonObject.transform.childCount; i++)
        {
            batonObject.transform.GetChild(i).gameObject.SetActive(false);
        }
    }

    private void TryTransferBaton()
    {
        if (Time.time - lastTransferTime < transferCooldown)
        {
            return;
        }

        Transform owner = playerHasBaton ? player.transform : npc.transform;
        Transform receiver = playerHasBaton ? npc.transform : player.transform;
        Vector3 batonPosition = GetBatonPosition(owner);
        Vector3 receiverPosition = receiver.position;
        batonPosition.y = 0f;
        receiverPosition.y = 0f;

        Vector3 ownerForward = owner.forward;
        ownerForward.y = 0f;

        Vector3 directionToReceiver = receiverPosition - owner.position;
        directionToReceiver.y = 0f;

        if (ownerForward.sqrMagnitude < 0.01f || directionToReceiver.sqrMagnitude < 0.01f)
        {
            return;
        }

        bool receiverIsInFront = Vector3.Dot(ownerForward.normalized, directionToReceiver.normalized) >= transferForwardDot;
        bool batonTouchedReceiver = Vector3.Distance(batonPosition, receiverPosition) <= batonTouchDistance;

        if (receiverIsInFront && batonTouchedReceiver)
        {
            TransferBaton();
        }
    }

    private void TransferBaton()
    {
        playerHasBaton = !playerHasBaton;
        lastTransferTime = Time.time;
        ApplyOwnership();
        MoveBatonToOwner();

        if (!playerHasBaton)
        {
            npc.PauseMovement(enemyPickupPauseDuration);
        }
    }

    private void StartRound(bool playerOwnsBaton)
    {
        roundTimer = roundDuration;
        ResetPositions();
        SetBatonOwner(playerOwnsBaton);
        UpdateHud();
    }

    private void SetBatonOwner(bool playerOwnsBaton)
    {
        playerHasBaton = playerOwnsBaton;
        lastTransferTime = Time.time;
        ApplyOwnership();
        MoveBatonToOwner();
    }

    private void ApplyOwnership()
    {
        player.SetHasBaton(playerHasBaton);
        npc.SetHasBaton(!playerHasBaton);

        if (batonRenderer != null)
        {
            batonRenderer.material.color = new Color(1f, 0.72f, 0.12f);
        }
    }

    private void MoveBatonToOwner()
    {
        if (batonObject == null)
        {
            return;
        }

        Transform owner = playerHasBaton ? player.transform : npc.transform;
        batonObject.transform.SetParent(owner);
        batonObject.transform.localPosition = new Vector3(0f, batonHeight, batonForwardOffset);
        batonObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        batonObject.transform.localScale = new Vector3(0.16f, 0.7f, 0.16f);
    }

    private Vector3 GetBatonPosition(Transform owner)
    {
        return owner.position + owner.forward * batonForwardOffset + Vector3.up * batonHeight;
    }

    private void ExplodeBaton()
    {
        bool playerLost = playerHasBaton;
        Vector3 explosionPosition = GetBatonPosition(playerLost ? player.transform : npc.transform);
        CreateExplosionObject(explosionPosition);

        if (playerLost)
        {
            enemyScore++;
        }
        else
        {
            playerScore++;
        }

        UpdateHud();

        if (playerScore >= scoreToWin || enemyScore >= scoreToWin)
        {
            FinishGame(playerScore >= scoreToWin ? "Player venceu!" : "Inimigo venceu!");
            return;
        }

        StartRound(playerLost);
    }

    private void CreateExplosionObject(Vector3 position)
    {
        GameObject explosionObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        explosionObject.name = "ExplosaoBastao";
        explosionObject.transform.position = position;
        explosionObject.transform.localScale = Vector3.one * 1.7f;

        Collider explosionCollider = explosionObject.GetComponent<Collider>();
        if (explosionCollider != null)
        {
            explosionCollider.enabled = false;
        }

        Renderer explosionRenderer = explosionObject.GetComponent<Renderer>();
        if (explosionRenderer != null)
        {
            explosionRenderer.material.color = new Color(1f, 0.22f, 0f, 0.75f);
        }

        Destroy(explosionObject, 0.55f);
    }

    private void FinishGame(string winnerMessage)
    {
        gameOver = true;
        player.SetInputEnabled(false);
        npc.SetMovementEnabled(false);

        if (batonObject != null)
        {
            batonObject.SetActive(false);
        }

        if (winnerText != null)
        {
            winnerText.text = winnerMessage;
        }

        if (endPanel != null)
        {
            endPanel.SetActive(true);
        }
    }

    private void ResetPositions()
    {
        player.transform.position = initialPlayerPosition;
        player.transform.rotation = initialPlayerRotation;
        player.ResetCameraLook();
        npc.transform.rotation = initialNpcRotation;
        npc.ResetTo(initialNpcPosition);
    }

    private void EnsureHud()
    {
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null)
        {
            uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        GameObject canvasObject = new GameObject("HUD Bastao", typeof(RectTransform));
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        scoreText = CreateText("Placar", canvasObject.transform, 34, FontStyle.Bold, TextAnchor.MiddleCenter);
        RectTransform scoreRect = scoreText.GetComponent<RectTransform>();
        scoreRect.anchorMin = new Vector2(0.5f, 1f);
        scoreRect.anchorMax = new Vector2(0.5f, 1f);
        scoreRect.pivot = new Vector2(0.5f, 1f);
        scoreRect.anchoredPosition = new Vector2(0f, -24f);
        scoreRect.sizeDelta = new Vector2(620f, 54f);

        timerText = CreateText("Timer", canvasObject.transform, 28, FontStyle.Bold, TextAnchor.MiddleCenter);
        RectTransform timerRect = timerText.GetComponent<RectTransform>();
        timerRect.anchorMin = new Vector2(0.5f, 1f);
        timerRect.anchorMax = new Vector2(0.5f, 1f);
        timerRect.pivot = new Vector2(0.5f, 1f);
        timerRect.anchoredPosition = new Vector2(0f, -76f);
        timerRect.sizeDelta = new Vector2(260f, 46f);

        CreateEndPanel(canvasObject.transform);
        EnsureEventSystem();
    }

    private Text CreateText(string objectName, Transform parent, int fontSize, FontStyle style, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.AddComponent<Text>();
        text.font = uiFont;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        Outline outline = textObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
        outline.effectDistance = new Vector2(2f, -2f);

        return text;
    }

    private void CreateEndPanel(Transform parent)
    {
        endPanel = new GameObject("FimDeJogo", typeof(RectTransform));
        endPanel.transform.SetParent(parent, false);

        RectTransform panelRect = endPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelImage = endPanel.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.62f);

        winnerText = CreateText("Vencedor", endPanel.transform, 58, FontStyle.Bold, TextAnchor.MiddleCenter);
        RectTransform winnerRect = winnerText.GetComponent<RectTransform>();
        winnerRect.anchorMin = new Vector2(0.5f, 0.5f);
        winnerRect.anchorMax = new Vector2(0.5f, 0.5f);
        winnerRect.pivot = new Vector2(0.5f, 0.5f);
        winnerRect.anchoredPosition = new Vector2(0f, 72f);
        winnerRect.sizeDelta = new Vector2(760f, 84f);

        restartButton = CreateButton("Jogar novamente", endPanel.transform);
        RectTransform buttonRect = restartButton.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = new Vector2(0f, -34f);
        buttonRect.sizeDelta = new Vector2(330f, 72f);
        restartButton.onClick.AddListener(RestartGame);

        endPanel.SetActive(false);
    }

    private Button CreateButton(string label, Transform parent)
    {
        GameObject buttonObject = new GameObject(label, typeof(RectTransform));
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(1f, 0.72f, 0.12f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.86f, 0.35f);
        colors.pressedColor = new Color(0.86f, 0.5f, 0.04f);
        button.colors = colors;

        Text buttonText = CreateText("Texto", buttonObject.transform, 28, FontStyle.Bold, TextAnchor.MiddleCenter);
        buttonText.text = label;
        buttonText.color = Color.black;
        RectTransform textRect = buttonText.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return button;
    }

    private void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
    }

    private void UpdateHud()
    {
        if (scoreText != null)
        {
            scoreText.text = $"Player {playerScore} x Inimigo {enemyScore}";
        }

        if (timerText != null)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(roundTimer));
            timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }

    private void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
