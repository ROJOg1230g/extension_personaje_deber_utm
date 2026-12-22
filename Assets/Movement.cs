using UnityEngine;

public class Movement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform posA;
    [SerializeField] private Transform posB;
    [SerializeField] private Transform targetCharacter;
    [SerializeField] private Animator animator;

    [Header("Setting")]
    [SerializeField] private float speed = 3f;
    [SerializeField] private float minDistance = 1.5f;
    [SerializeField] private float lookUmbral = .6f;
    [SerializeField] private float maxDistance = 25f;
    [SerializeField] private float rotateSpeed = 8f;
    [SerializeField] private float waitDuration = 3f;

    public Vector3 patrolTarget{get; private set;}
    public Vector3 chaseOrigen{get; private set;}

    public StateMachine machine {get; private set;}

    public FollowState follow{get; private set;}
    public PatrolState patrol{get; private set;}
    public IdleState idle{get; private set;}
    public ReturnState returnState{get; private set;}
    public Transform TargetCharacter { get => targetCharacter;}

    void Awake()
    { 
        machine = new StateMachine();

        follow = new FollowState(this);
        patrol = new PatrolState(this);
        idle = new IdleState(this, waitDuration);
        returnState = new ReturnState(this);
    }
    void Start()
    {
        transform.position = posA.position;
        patrolTarget = posB.position;

        machine.ChangeState(patrol);

    }
    void Update()
    {
       machine.Tick();
    }

    public void Move(Vector3 destination)
    {

        Vector3 direction = destination - transform.position;

        direction.y = 0f;

        if(direction.sqrMagnitude > 0.001f)
        {
            Quaternion rotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                rotation,
                1 - Mathf.Exp(-rotateSpeed * Time.deltaTime)
            );
        }
        transform.position = Vector3.MoveTowards(
                transform.position,
                destination,
                speed * Time.deltaTime
            );
             
    }

    public bool HasArribed(Vector3 destination)
    {
        return (destination - transform.position).sqrMagnitude < .001f;
    }

    public void ChangePatrolTarget()
    {
        patrolTarget = patrolTarget == posB.position
            ? posA.position: posB.position;
    }

    public bool CanSeePlayer()
    {
        if(TargetCharacter == null) return false;

        Vector3 direction = (TargetCharacter.position - transform.position).normalized;

        float look = Vector3.Dot(transform.forward, direction);

        return look >= lookUmbral;
    }
    public bool IsNearPlayer()
    {
        if(TargetCharacter == null) return false;

        return (TargetCharacter.position - transform.position).sqrMagnitude <= (minDistance * minDistance);
    }


    public void SetChaseOrigen()
    {
        chaseOrigen = transform.position;
    }

    public bool ExceededDistance()
    {
        if(TargetCharacter == null) return false;

        return (TargetCharacter.position - chaseOrigen).sqrMagnitude > (maxDistance * maxDistance);
    }

    public void SetWalking(bool changeWalk)
    {
        animator.SetBool("isWalking", changeWalk);
    }


}
