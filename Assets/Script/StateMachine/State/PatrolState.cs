using UnityEngine;

public class PatrolState : IState
{
    private Movement npc;
    public PatrolState(Movement npc)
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

        if(npc.HasArribed(npc.patrolTarget))
        {
            npc.ChangePatrolTarget();

            npc.idle.SetRason(idleReason.patrol);
            npc.machine.ChangeState(npc.idle);
            return;
        }

        if (npc.CanSeePlayer())
        {
            npc.SetChaseOrigen();

            npc.machine.ChangeState(npc.follow);
        }
    }
    public void Exit()
    {
        
    }
}
