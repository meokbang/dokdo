using UnityEngine;

// 플레이어의 이동과 지형별 이동 속도를 관리하는 컴포넌트
[DefaultExecutionOrder(-100)]
public class Move : MonoBehaviour
{
    // SerializeField: private 변수도 Unity Inspector에서 설정할 수 있게 함
    [SerializeField] float flatSpeed = 5f;       // 평지에서의 이동 속도
    [SerializeField] float uphillSpeed = 2.5f;   // 오르막으로 이동할 때의 속도
    [SerializeField] float downhillSpeed = 7f;   // 내리막으로 이동할 때의 속도
    [SerializeField] float slopeSideSpeed = 3.5f;  // 경사면을 옆으로 이동할 때의 속도

    [Header("달리기")]
    [Tooltip("Shift를 누르는 동안 현재 지형 이동 속도에 곱하는 값입니다.")]
    [Min(1f)] [SerializeField] float runSpeedMultiplier = 2f;
    public bool IsMoving => !InputBlocked && input.sqrMagnitude > 0.0001f;
    public bool IsRunning => IsMoving && GameplayInput.RunHeld;
    bool chiefReminderShown;

    [Header("돌 상호작용 후 방향 전환 잠금")]
    [Min(0f)] [SerializeField] float interactionFacingLockDuration = 0.5f;
    float facingLockedUntil = float.NegativeInfinity;
    public bool FacingLocked => Time.unscaledTime < facingLockedUntil;
    public void LockFacingForInteraction()
    {
        facingLockedUntil = Time.unscaledTime + interactionFacingLockDuration;
    }

    public Vector2 FacingDirection { get; private set; } = Vector2.down;
    [Header("방향키와 Z 동시 입력 판정")]
    [Tooltip("Z 직전 이 시간 안에 바뀐 방향은 무시하고 전환 전 방향으로 상호작용합니다.")]
    [Min(0f)] [SerializeField] float simultaneousInputWindow = 0.1f;
    struct FacingChange
    {
        public float time;
        public Vector2 previous;
    }
    readonly System.Collections.Generic.List<FacingChange> facingChanges =
        new System.Collections.Generic.List<FacingChange>();
    Vector2 interactionDirection = Vector2.down;
    int interactionFrame = -1;
    // 감지와 밀기가 같은 Z 입력의 방향을 사용한다.
    public Vector2 CaptureInteractionDirection()
    {
        if (interactionFrame != Time.frameCount)
        {
            interactionDirection = ResolveInteractionDirection(Time.unscaledTime);
            FacingDirection = interactionDirection;
            facingChanges.Clear();
            interactionFrame = Time.frameCount;
        }
        return interactionDirection;
    }
    Vector2 ResolveInteractionDirection(float now)
    {
        Vector2 result = FacingDirection;
        float cutoff = now - simultaneousInputWindow;
        for (int i = facingChanges.Count - 1; i >= 0; i--)
        {
            if (facingChanges[i].time < cutoff) break;
            result = facingChanges[i].previous;
        }
        return result;
    }
    public void SetFacingDirection(Vector2 direction)
    {
        if (FacingLocked || InputBlocked || direction.sqrMagnitude == 0f) return;
        Vector2 next = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
            ? new Vector2(Mathf.Sign(direction.x), 0f)
            : new Vector2(0f, Mathf.Sign(direction.y));
        if (next == FacingDirection) return;
        float now = Time.unscaledTime;
        facingChanges.RemoveAll(change => change.time < now - simultaneousInputWindow);
        facingChanges.Add(new FacingChange { time = now, previous = FacingDirection });
        FacingDirection = next;
    }

    Rigidbody2D rb;           // 플레이어의 2D 물리 이동을 담당하는 컴포넌트
    Vector2 input;            // 사용자가 입력한 이동 방향을 저장
    TerrainZone currentTerrain; // 플레이어가 현재 들어가 있는 지형 영역

    // 외부에서는 입력 차단 상태를 읽을 수 있지만,
    // 값을 직접 변경하는 것은 이 클래스 내부에서만 가능
    bool externalInputBlocked;
    bool climbingInputBlocked;
    bool pushMovementBlocked;
    bool ratInteractionBlocked;
    bool dialogueInputBlocked;
    bool menuInputBlocked;
    public bool InputBlocked => climbingInputBlocked || OtherInputBlocked;
    public bool CanControlClimbing => climbingInputBlocked && !OtherInputBlocked;
    bool OtherInputBlocked => SceneLoadingScreen.Busy || ActionQuickSlotController.IsBlocking || PaperNote.IsBlocking || ChiefDialogue.IsTransitioning || OpeningSequence.IsRunning || NotebookController.BlocksPlayer || externalInputBlocked || pushMovementBlocked || ratInteractionBlocked || dialogueInputBlocked || menuInputBlocked;

    // 메뉴 잠금은 대화/돌 밀기의 잠금과 별개로 해제한다.
    public void SetClimbingInputBlocked(bool blocked)
    {
        climbingInputBlocked = blocked;
        if (blocked)
        {
            input = Vector2.zero;
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
    }

    public void SetMenuInputBlocked(bool blocked)
    {
        menuInputBlocked = blocked;
        if (blocked)
        {
            input = Vector2.zero;
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
    }

    public void ResetAfterTeleport(Vector2 destination)
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        input = Vector2.zero;
        pushMovementBlocked = false;
        ratInteractionBlocked = false;
        facingLockedUntil = float.NegativeInfinity;
        FacingDirection = Vector2.down;
        interactionDirection = Vector2.down;
        interactionFrame = -1;
        facingChanges.Clear();
        currentTerrain = null;
        transform.position = new Vector3(destination.x, destination.y, transform.position.z);
        if (rb != null) { rb.position = destination; rb.linearVelocity = Vector2.zero; rb.angularVelocity = 0f; }
    }

    public void SetDialogueInputBlocked(bool blocked)
    {
        dialogueInputBlocked = blocked;
        if (blocked) { input = Vector2.zero; if (rb != null) rb.linearVelocity = Vector2.zero; }
    }

    public void SetRatInteractionBlocked(bool blocked)
    {
        ratInteractionBlocked = blocked;
        if (blocked) { input = Vector2.zero; if (rb != null) rb.linearVelocity = Vector2.zero; }
    }

    public void SetPushMovementBlocked(bool blocked)
    {
        pushMovementBlocked = blocked;
        if (blocked)
        {
            input = Vector2.zero;
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
    }

    // 외부에서 호출하여 플레이어 입력을 차단하거나 다시 허용하는 함수
    public void SetInputBlocked(bool blocked)
    {
        // 전달받은 값으로 입력 차단 상태를 설정
        externalInputBlocked = blocked;

        // 입력을 차단하는 경우
        if (blocked)
        {
            // 저장된 이동 입력을 지워 이동 방향을 초기화
            input = Vector2.zero;

            // Rigidbody2D가 준비되어 있다면 현재 이동도 즉시 멈춤
            if (rb != null) rb.linearVelocity = Vector2.zero;


            
        }
    }

    // 스크립트 인스턴스가 초기화될 때 호출되는 함수
    void Awake()
    {
        // 이 스크립트가 붙어 있는 게임 오브젝트의 Rigidbody2D를 가져옴
        rb = GetComponent<Rigidbody2D>();
    }

    // 매 프레임 호출되는 함수: 사용자의 이동 입력을 확인
    void Update()
    {
        // 입력이나 방향을 갱신하기 전에 Z를 처리해서 기존 방향을 보존한다.
        if (GameplayInput.InteractPressed)
        {
            CaptureInteractionDirection();
            input = Vector2.zero;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }
        // 입력이 차단되어 있으면 이동 입력을 지우고 함수를 종료
        if (InputBlocked) { input = Vector2.zero; return; }

        // 수평 입력을 읽음: 기본 설정에서 왼쪽 -1, 오른쪽 1, 입력 없음 0
        float x = GameplayInput.MovementAxes.x;

        // 수직 입력을 읽음: 기본 설정에서 아래쪽 -1, 위쪽 1, 입력 없음 0
        float y = GameplayInput.MovementAxes.y;

        // 수평·수직 입력으로 이동 방향을 만들고 길이를 1로 정규화
        // 대각선으로 이동할 때 직선 이동보다 빨라지는 것을 방지
        // 입력이 없으면 Vector2.zero가 유지됨
        input = new Vector2(x, y).normalized;
        // 잠금 중에는 방향키가 들어와도 바라보는 방향을 바꾸지 않는다.
        SetFacingDirection(input);
    }

    // 일정한 물리 업데이트 간격마다 호출되는 함수
    void FixedUpdate()
    {
        // 현재 지형과 이동 방향에 맞는 속도를 계산
        float speed = GetMoveSpeed();
        if (IsRunning) speed *= Mathf.Max(1f, runSpeedMultiplier);

        // 입력이 차단되어 있으면 속도를 0으로 설정
        // 차단되지 않았다면 이동 방향 × 이동 속도로 Rigidbody2D의 속도를 설정
        Vector2 velocity = input * speed;
        if (!InputBlocked && SlopePassage.TryGetVelocity(this, rb.position, input, speed,
            Time.fixedDeltaTime, out Vector2 slopeVelocity)) velocity = slopeVelocity;
        if (!InputBlocked && ChiefDialogue.Progress == ChiefDialogue.Stage.Accepted &&
            gameObject.scene.path == StorageBookState.MainScenePath)
            RestrictVillageDescent(ref velocity);
        rb.linearVelocity = InputBlocked ? Vector2.zero : velocity;
    }

    void RestrictVillageDescent(ref Vector2 velocity)
    {
        // 긴 계단의 두 난간이 시작되는 높이에서 아래로 넘어가는 이동만 막는다.
        const float stairTop = 27.9f;
        Vector2 position = rb.position;
        if (position.y > stairTop + .75f)
            chiefReminderShown = false;

        Vector2 next = position + velocity * Time.fixedDeltaTime;
        if (position.y < stairTop || next.y >= stairTop || next.x < -9f || next.x > -6f) return;

        velocity.y = 0f;
        if (chiefReminderShown || DialogueSystem.AnyDialogueOpen || MapTransitionManager.IsTravelInProgress) return;
        var dialogue = DialogueSystem.FindFor(gameObject);
        if (dialogue != null)
            chiefReminderShown = dialogue.ShowConversation("플레이어",
                new[] { "촌장님의 시선이 느껴지는 것 같다. 촌장님께 가보자." },
                null, isPlayerLine: true, speakerPlayer: this);
    }

    // 현재 지형과 입력 방향에 따라 사용할 이동 속도를 반환하는 함수
    float GetMoveSpeed()
    {
        // 어떤 지형 영역에도 들어가 있지 않거나 현재 지형이 평지라면
        if (currentTerrain == null ||
            currentTerrain.terrainType == TerrainType.Flat)
        {
            // 평지 이동 속도를 사용
            return flatSpeed;
        }

        // 현재 지형의 오르막 방향을 정규화하여 방향 비교에 사용
        Vector2 uphill = currentTerrain.uphillDirection.normalized;

        // 이동 방향과 오르막 방향의 내적을 계산
        // 두 방향이 같으면 1, 직각이면 0, 반대이면 -1에 가까움
        float dot = Vector2.Dot(input, uphill);

        // 이동 방향이 오르막 방향과 충분히 비슷한 경우
        if (dot > 0.5f)
        {
            // 오르막 이동 속도를 사용
            return uphillSpeed;
        }
        // 이동 방향이 오르막 방향의 반대쪽과 충분히 비슷한 경우
        else if (dot < -0.5f)
        {
            // 내리막 이동 속도를 사용
            return downhillSpeed;
        }
        // 위 두 조건에 해당하지 않는 경우
        else
        {
            // 경사면을 옆으로 가로지르는 이동 속도를 사용
            return slopeSideSpeed;
        }
    }

    // 다른 Collider2D의 Trigger 영역과 접촉하기 시작할 때 호출
    void OnTriggerEnter2D(Collider2D collision)
    {
        // 접촉한 Collider2D와 같은 게임 오브젝트에서 TerrainZone을 찾음
        TerrainZone terrain = collision.GetComponent<TerrainZone>();

        // TerrainZone이 있는 지형 영역일때만 
        if (terrain != null)
        {
            // 해당 지형을 현재 지형으로 저장
            currentTerrain = terrain;
        }
    }

    // 다른 Collider2D의 Trigger 영역과 접촉이 끝날 때 호출
    void OnTriggerExit2D(Collider2D collision)
    {
        // 벗어난 Collider2D와 같은 게임 오브젝트에서 TerrainZone을 찾음
        TerrainZone terrain = collision.GetComponent<TerrainZone>();

        // 벗어난 지형이 현재 저장된 지형과 같다면
        if (terrain == currentTerrain)
        {
            // 현재 지형 정보를 비우고
            // 이후 이동 속도 계산에서는 평지 속도를 사용
            currentTerrain = null;
        }
    }
}
