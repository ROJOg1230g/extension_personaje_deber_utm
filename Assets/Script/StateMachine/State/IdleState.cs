using UnityEngine;

public enum idleReason
{
    follow,
    patrol
}

public class IdleState : IState
{
    private Movement npc;
    private float waitDuration = 0;
    private float timer = 0;
    private idleReason reason;
    public IdleState(Movement npc, float waitDuration)
    {
        this.npc = npc;
        this.waitDuration = waitDuration;
    }

    public void SetRason(idleReason reason)
    {
        this.reason = reason;
    }
    public void Enter()
    {
        timer = 0f;
        npc.SetWalking(false);
    }
    public void Tick()
    {
        if (reason == idleReason.patrol)
        {
            timer += Time.deltaTime;
            if (npc.CanSeePlayer())
            {
                npc.SetChaseOrigen();
                npc.machine.ChangeState(npc.follow);
                return;
            }
            if (timer >= waitDuration)
            {
                npc.machine.ChangeState(npc.patrol);
            }
        }
        else
        {
            if (npc.TargetCharacter == null || npc.ExceededDistance())
            {
                npc.machine.ChangeState(npc.returnState);
                return;
            }

            if (!npc.IsNearPlayer())
            {
                npc.machine.ChangeState(npc.follow);
                return;
            }
        }
    }
    
    public void Exit()
    {
        
    }
}
