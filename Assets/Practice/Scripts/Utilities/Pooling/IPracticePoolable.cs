public interface IPracticePoolable
{
    // Invoked right after an instance is activated from the pool.
    void OnTakenFromPool();

    // Invoked right before an instance is deactivated and returned to the pool.
    void OnReturnedToPool();

    // Resets runtime counters, velocities, and transient flags to default state.
    void ResetRuntimeState();
}