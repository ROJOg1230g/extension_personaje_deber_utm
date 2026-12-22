using UnityEngine;

public class FollowState : IState
{
    private Movement npc;
    public FollowState(Movement npc)
    {
        this.npc = npc;
    }
    public void Enter()
    {
        npc.SetWalking(true);
        
    }
    public void Tick()
    {
        if(npc.TargetCharacter == null || npc.ExceededDistance())
        {
            npc.machine.ChangeState(npc.returnState);
            return;
        }

        if (npc.IsNearPlayer())
        {
            npc.idle.SetRason(idleReason.follow);
            npc.machine.ChangeState(npc.idle);
            return;
        }

        npc.Move(npc.TargetCharacter.position);
        
    }
    public void Exit()
    {
        
    }
}
