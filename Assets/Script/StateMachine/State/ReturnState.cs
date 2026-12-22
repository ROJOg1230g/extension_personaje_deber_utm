using UnityEngine;

public class ReturnState : IState
{
    private Movement npc;
    public ReturnState(Movement npc)
    {
        this.npc = npc;
    }
    public void Enter()
    {
        npc.SetWalking(true);
    }
    public void Tick()
    {
        npc.Move(npc.patrolTarget);

        if (npc.HasArribed(npc.patrolTarget))
        {
            npc.ChangePatrolTarget();
            npc.machine.ChangeState(npc.patrol);
        }


        
    }
    public void Exit()
    {
        
    }
}
