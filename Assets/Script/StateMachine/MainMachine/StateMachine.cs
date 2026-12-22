public class StateMachine
{
    public IState currentState {get; private set;}

    public void ChangeState(IState newState)
    {
        if(currentState == newState) return;

        currentState?.Exit();

        currentState = newState;

        currentState?.Enter();
    }

    public void Tick()
    {
        currentState?.Tick();
    }
}
