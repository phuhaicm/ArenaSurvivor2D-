using UnityEngine;

public class PracticeXPAttractable : HaiMonoBehaviour, IPracticePoolable
{
    [Header("Attraction Settings")]
    [SerializeField, Min(0f)] private float initalAttractionSpeed = 3f;
    [SerializeField, Min(0f)] private float attractionAcceleration = 8f;
    [SerializeField, Min(0f)] private float maxiumAttractionSpeed = 11f;

    [SerializeField] private Rigidbody2D orbRigidbody;

    private float currentAttractionSpeed;
    private Transform attractionTarget;

    public Transform AttractionTarget => attractionTarget;
    public bool HasAttractionTartget => attractionTarget != null;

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
        currentAttractionSpeed = initalAttractionSpeed;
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
        if (!HasAttractionTartget) return;

        UpdateAttractionSpeed(Time.fixedDeltaTime);
        MoveTowardsTarget(Time.fixedDeltaTime);
    }

    private void UpdateAttractionSpeed(float deltaTime)
    {
        currentAttractionSpeed =
            Mathf.MoveTowards(
                currentAttractionSpeed,
                maxiumAttractionSpeed,
                attractionAcceleration * deltaTime
            );
    }

    public void SetAttractionTarget(Transform newTarget)
    {
        if (newTarget == null) return;
        if (attractionTarget != null) return;

        attractionTarget = newTarget;
        currentAttractionSpeed = initalAttractionSpeed;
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
        currentAttractionSpeed = initalAttractionSpeed;
    }

    public void OnTakenFromPool()
    {
        CleanAttractionTarget();
    }

    public void OnReturnedToPool()
    {
        CleanAttractionTarget();
    }

    public void ResetRuntimeState()
    {
        CleanAttractionTarget();
    }
}