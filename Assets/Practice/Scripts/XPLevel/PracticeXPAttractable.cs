using UnityEngine;
using UnityEngine.Serialization;

public class PracticeXPAttractable : HaiMonoBehaviour, IPracticePoolable
{
    [Header("Attraction Settings")]
    [FormerlySerializedAs("initalAttractionSpeed")]
    [SerializeField, Min(0f)] private float initialAttractionSpeed = 3f;
    [SerializeField, Min(0f)] private float attractionAcceleration = 8f;
    [FormerlySerializedAs("maxiumAttractionSpeed")]
    [SerializeField, Min(0f)] private float maximumAttractionSpeed = 11f;

    [SerializeField] private Rigidbody2D orbRigidbody;

    private float currentAttractionSpeed;
    private Transform attractionTarget;

    public Transform AttractionTarget => attractionTarget;
    public bool HasAttractionTarget => attractionTarget != null;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (orbRigidbody == null)
        {
            orbRigidbody = GetComponent<Rigidbody2D>();
        }
    }

    protected override void Awake()
    {
        base.Awake();
        currentAttractionSpeed = initialAttractionSpeed;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        CleanAttractionTarget();
    }

    protected override void OnDisable()
    {
        CleanAttractionTarget();
        base.OnDisable();
    }

    private void FixedUpdate()
    {
        if (!HasAttractionTarget) return;

        UpdateAttractionSpeed(Time.fixedDeltaTime);
        MoveTowardsTarget(Time.fixedDeltaTime);
    }

    private void UpdateAttractionSpeed(float deltaTime)
    {
        currentAttractionSpeed =
            Mathf.MoveTowards(
                currentAttractionSpeed,
                maximumAttractionSpeed,
                attractionAcceleration * deltaTime
            );
    }

    public void SetAttractionTarget(Transform newTarget)
    {
        if (newTarget == null) return;
        if (attractionTarget != null) return;

        attractionTarget = newTarget;
        currentAttractionSpeed = initialAttractionSpeed;
    }

    private void MoveTowardsTarget(float deltaTime)
    {
        Vector2 currentPosition = orbRigidbody != null ? orbRigidbody.position : (Vector2)transform.position;
        Vector2 targetPosition = attractionTarget.position;

        float movementThisFrame = currentAttractionSpeed * deltaTime;
        Vector2 newPosition = Vector2.MoveTowards(
            currentPosition,
            targetPosition,
            movementThisFrame
        );

        if (orbRigidbody != null)
        {
            orbRigidbody.MovePosition(newPosition);
        }
        else
        {
            transform.position = newPosition;
        }
    }

    private void CleanAttractionTarget()
    {
        attractionTarget = null;
        currentAttractionSpeed = initialAttractionSpeed;
    }

    public void OnTakenFromPool()
    {
        LoadComponents();
        CleanAttractionTarget();
        if (orbRigidbody != null)
        {
            orbRigidbody.position = transform.position;
            orbRigidbody.velocity = Vector2.zero;
            orbRigidbody.angularVelocity = 0f;
        }
    }

    public void OnReturnedToPool()
    {
        CleanAttractionTarget();
        if (orbRigidbody != null)
        {
            orbRigidbody.velocity = Vector2.zero;
            orbRigidbody.angularVelocity = 0f;
        }
    }

    public void ResetRuntimeState()
    {
        CleanAttractionTarget();
    }
}