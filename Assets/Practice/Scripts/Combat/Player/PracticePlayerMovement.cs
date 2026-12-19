using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PracticePlayerMovement : HaiMonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField, Min(0f)]
    private float moveSpeed = 5.5f;

    [SerializeField, Min(1f)]
    private float acceleration = 42f;

    [SerializeField, Min(1f)]
    private float deceleration = 36f;

    [Header("Bounds Settings")]
    [SerializeField] private float minX = -8f;
    [SerializeField] private float maxX = 8f;
    [SerializeField] private float minY = -4f;
    [SerializeField] private float maxY = 4f;

    [Header("Components")]
    [SerializeField] private Rigidbody2D playerRigidbody;
    [SerializeField] private Collider2D playerCollider;

    private bool canMove = true;
    private Vector2 movementInput;
    private Vector2 currentVelocity;
    private Vector2 cachedColliderExtents;
    private bool hasCachedColliderExtents;

    public float MoveSpeed => moveSpeed;
    public Vector2 MovementInput => movementInput;
    public Vector2 CurrentVelocity => currentVelocity;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (playerRigidbody == null)
        {
            playerRigidbody = GetComponent<Rigidbody2D>();
        }

        if (playerCollider == null)
        {
            playerCollider = GetComponent<Collider2D>();
        }

        CacheColliderExtents();
    }

    private void CacheColliderExtents()
    {
        if (playerCollider == null)
        {
            cachedColliderExtents = Vector2.zero;
            hasCachedColliderExtents = false;
            return;
        }

        // Dùng bán kính cố định không đổi theo góc xoay tàu để tránh rung biên khi vừa xoay vừa sát mép màn hình
        Vector2 extents = playerCollider.bounds.extents;
        float stableExtent = Mathf.Max(extents.x, extents.y);
        cachedColliderExtents = new Vector2(stableExtent, stableExtent);
        hasCachedColliderExtents = true;
    }

    private void Update()
    {
        if (!canMove) return;
        ReadMovementInput();
    }

    private void FixedUpdate()
    {
        if (!canMove) return;
        Move();
    }

    private void ReadMovementInput()//vì update chạy theo từng frame hìnhnên tốc độ di chuyển sẽ tùy thuộc vào tốc độ máy tính ảnh 
    {
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        float verticalInput = Input.GetAxisRaw("Vertical");

        movementInput = new Vector2(
            horizontalInput,
            verticalInput
        ).normalized;
    }

    private void Move()
    {
        Vector2 targetVelocity = movementInput * moveSpeed;
        float accelRate = movementInput.sqrMagnitude > 0.001f ? acceleration : deceleration;

        currentVelocity = Vector2.MoveTowards(
            currentVelocity,
            targetVelocity,
            accelRate * Time.fixedDeltaTime
        );

        // Xóa vận tốc dư từ va chạm vật lý (Dynamic RB2D, LinearDrag = 0) để không xung đột với MovePosition gây khựng
        playerRigidbody.velocity = Vector2.zero;
        playerRigidbody.angularVelocity = 0f;

        Vector2 displacement = currentVelocity * Time.fixedDeltaTime;
        Vector2 targetPosition = playerRigidbody.position + displacement;
        Vector2 clampedPosition = ClampPositionToBounds(targetPosition);

        playerRigidbody.MovePosition(clampedPosition);
    }

    protected Vector2 ClampPositionToBounds(Vector2 targetPosition)
    {
        if (!hasCachedColliderExtents)
        {
            CacheColliderExtents();
        }

        Vector2 colliderExtents = cachedColliderExtents;

        float allowedMinX = minX + colliderExtents.x;
        float allowedMaxX = maxX - colliderExtents.x;
        float allowedMinY = minY + colliderExtents.y;
        float allowedMaxY = maxY - colliderExtents.y;

        if (!HasValidMovementArea(allowedMinX, allowedMaxX, allowedMinY, allowedMaxY))
        {
            Debug.LogWarning("Player movement area is invalid. Please check the bounds settings.");
            return playerRigidbody.position;
        }

        float clampedX = Mathf.Clamp(targetPosition.x, allowedMinX, allowedMaxX);
        float clampedY = Mathf.Clamp(targetPosition.y, allowedMinY, allowedMaxY);

        return new Vector2(clampedX, clampedY);
    }

    protected bool HasValidMovementArea(
        float allowedMinX,
        float allowedMaxX,
        float allowedMinY,
        float allowedMaxY
    )
    {
        return allowedMinX < allowedMaxX && allowedMinY < allowedMaxY;
    }

    protected void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 boundsCenter = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f);

        Vector3 boundsSize = new Vector3(maxX - minX, maxY - minY, 0f);
        Gizmos.DrawWireCube(boundsCenter, boundsSize);
    }

    public void SetMoveEnable(bool isEnabled)
    {
        canMove = isEnabled;

        if (!canMove)
        {
            movementInput = Vector2.zero; // xóa input còn dư
            currentVelocity = Vector2.zero;
            if (playerRigidbody != null)
            {
                playerRigidbody.velocity = Vector2.zero;
            }
        }
    }

    public void AddMoveSpeed(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        moveSpeed += amount;
    }
}