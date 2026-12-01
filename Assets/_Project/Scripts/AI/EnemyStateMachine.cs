public class EnemyStateMachine
{
    public AIState Current { get; private set; }

    public void SetState(AIState next)
    {
        if (ReferenceEquals(Current, next))
            return;

        Current?.Exit();
        Current = next;
        Current?.Enter();
    }

    public void Tick()
    {
        Current?.Tick();
    }
}
