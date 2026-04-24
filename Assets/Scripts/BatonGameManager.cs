using UnityEngine;

public class BatonGameManager : MonoBehaviour
{
    [Header("Estado inicial")]
    [SerializeField] private bool playerStartsWithBaton = true;

    [Header("Regras")]
    [SerializeField] private float touchDistance = 1.4f;
    [SerializeField] private float transferCooldown = 0.4f;
    [SerializeField] private float npcSpawnDistance = 6f;

    private PlayerController player;
    private NpcController npc;
    private bool playerHasBaton;
    private float lastTransferTime = -10f;
    private int captureCount;
    private float survivalTime;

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

        npc.Configure(player.transform);
        SetBatonOwner(playerStartsWithBaton);
    }

    void Update()
    {
        if (player == null || npc == null)
        {
            return;
        }

        survivalTime += Time.deltaTime;

        if (Time.time - lastTransferTime < transferCooldown)
        {
            return;
        }

        Vector3 flatPlayerPosition = player.transform.position;
        flatPlayerPosition.y = 0f;

        Vector3 flatNpcPosition = npc.transform.position;
        flatNpcPosition.y = 0f;

        if (Vector3.Distance(flatPlayerPosition, flatNpcPosition) <= touchDistance)
        {
            TransferBaton();
        }
    }

    private NpcController CreateNpc()
    {
        GameObject npcObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        npcObject.name = "NPC";
        npcObject.transform.position = player.transform.position + player.transform.forward * npcSpawnDistance;

        Rigidbody rigidbodyComponent = npcObject.AddComponent<Rigidbody>();
        rigidbodyComponent.useGravity = false;
        rigidbodyComponent.isKinematic = true;
        rigidbodyComponent.constraints = RigidbodyConstraints.FreezeRotation;

        return npcObject.AddComponent<NpcController>();
    }

    private void TransferBaton()
    {
        captureCount++;
        playerHasBaton = !playerHasBaton;
        lastTransferTime = Time.time;
        ApplyOwnership();

        Debug.Log($"Bastao trocou de lado. Capturas: {captureCount} | Tempo: {survivalTime:F1}s");
    }

    private void SetBatonOwner(bool playerOwnsBaton)
    {
        playerHasBaton = playerOwnsBaton;
        lastTransferTime = Time.time;
        ApplyOwnership();
    }

    private void ApplyOwnership()
    {
        player.SetHasBaton(playerHasBaton);
        npc.SetHasBaton(!playerHasBaton);
    }
}
