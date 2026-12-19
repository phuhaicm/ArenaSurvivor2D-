using UnityEngine;

public class PracticeBulletMovement : HaiMonoBehaviour, IPracticePoolable
{
    [SerializeField]
    private float moveSpeed = 12f;

    [SerializeField]
    private Rigidbody2D bulletRigidbody;

    private Vector2 moveDirection;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        LoadRigidbody();
    }

    private void LoadRigidbody()
    {
        if (bulletRigidbody != null) return;
        bulletRigidbody = GetComponent<Rigidbody2D>();
    }

    protected override void ResetValues()
    {
        base.ResetValues();
        moveSpeed = 12f;
    }

    private void FixedUpdate()
    {
        if (moveDirection.sqrMagnitude <= 0.0001f) return;

        Vector2 displacement = moveDirection * (moveSpeed * Time.fixedDeltaTime);
        if (bulletRigidbody != null)
        {
            bulletRigidbody.MovePosition(bulletRigidbody.position + displacement);
        }
        else
        {
            transform.position += (Vector3)displacement;
        }
    }

    public void SetDirection(Vector2 direction)
    {
        moveDirection = direction.normalized;

        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
        //đổi vector hướng thành góc độ phải là 0, lên trên là 90 trái là 180 toán học góc xoay

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        if (bulletRigidbody != null)
        {
            bulletRigidbody.SetRotation(angle);
        }
    }

    public void OnTakenFromPool()
    {
        LoadRigidbody();
        if (bulletRigidbody != null)
        {
            bulletRigidbody.position = transform.position;
            bulletRigidbody.velocity = Vector2.zero;
            bulletRigidbody.angularVelocity = 0f;
        }
    }

    public void OnReturnedToPool()
    {
        moveDirection = Vector2.zero;
        if (bulletRigidbody != null)
        {
            bulletRigidbody.velocity = Vector2.zero;
            bulletRigidbody.angularVelocity = 0f;
        }
    }

    public void ResetRuntimeState()
    {
        moveDirection = Vector2.zero;
    }
}