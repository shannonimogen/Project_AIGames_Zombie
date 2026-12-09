using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ZombieAI : MonoBehaviour
{
    public enum ZombieState
    {
        Patrol,
        Investigate,
        Chase,
        Search
    }

    [Header("Player Reference")]
    public Transform player;

    [Header("Movement Settings")]
    public float patrolSpeed = 1.2f;
    public float investigateSpeed = 1.8f;
    public float chaseSpeed = 3.5f;

    [Header("Patrol Settings")]
    public float patrolRadius = 6f;
    public float patrolWaitTime = 2f;

    [Header("Vision Settings")]
    public float viewDistance = 8f;
    public float viewAngle = 90f;
    public float crouchVisionMultiplier = 0.5f;
    public float eyeHeight = 1.5f;
    public LayerMask obstacleMask;

    [Header("Search Settings")]
    public float loseTargetTime = 3f;
    public float searchDuration = 4f;
    public float chaseStoppingDistance = 1.2f;

    [Header("Debug")]
    public ZombieState currentState;
    public bool canSeePlayer;
    public bool canHearPlayer;
    public bool showDetection = true;

    private NavMeshAgent agent;
    private Animator animator;
    private PlayerMovement playerMovement;
    private PlayerNoise playerNoise;

    private Vector3 patrolOrigin;
    private Vector3 lastKnownPosition;

    private float patrolTimer;
    private float lostTargetTimer;
    private float searchTimer;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();

        patrolOrigin = transform.position;

        if (player == null)
        {
            GameObject target = GameObject.Find("Player");

            if (target != null)
                player = target.transform;
        }

        if (player != null)
        {
            playerMovement =
                player.GetComponent<PlayerMovement>();

            playerNoise =
                player.GetComponent<PlayerNoise>();
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogWarning(
                name + " is not on a NavMesh."
            );

            enabled = false;
            return;
        }

        ChangeState(ZombieState.Patrol);
    }

    void Update()
    {
        if (!agent.isOnNavMesh)
            return;

        canSeePlayer = CheckVision();
        canHearPlayer = CheckHearing();

        // Vision has the highest priority
        if (canSeePlayer)
        {
            lastKnownPosition = player.position;
            lostTargetTimer = 0f;

            if (currentState != ZombieState.Chase)
                ChangeState(ZombieState.Chase);
        }
        else if (canHearPlayer &&
                 currentState != ZombieState.Chase)
        {
            lastKnownPosition = player.position;

            if (currentState != ZombieState.Investigate)
            {
                ChangeState(ZombieState.Investigate);
            }
            else
            {
                MoveTo(lastKnownPosition);
            }
        }

        switch (currentState)
        {
            case ZombieState.Patrol:
                UpdatePatrol();
                break;

            case ZombieState.Investigate:
                UpdateInvestigate();
                break;

            case ZombieState.Chase:
                UpdateChase();
                break;

            case ZombieState.Search:
                UpdateSearch();
                break;
        }

        UpdateAnimation();
    }

    // =========================
    // STATE MACHINE
    // =========================

    void ChangeState(ZombieState newState)
    {
        currentState = newState;
        agent.isStopped = false;

        switch (newState)
        {
            case ZombieState.Patrol:

                agent.speed = patrolSpeed;
                agent.stoppingDistance = 0.2f;

                patrolTimer = 0f;
                SetRandomPatrolPoint();

                break;

            case ZombieState.Investigate:

                agent.speed = investigateSpeed;
                agent.stoppingDistance = 0.3f;

                MoveTo(lastKnownPosition);

                break;

            case ZombieState.Chase:

                agent.speed = chaseSpeed;
                agent.stoppingDistance =
                    chaseStoppingDistance;

                lostTargetTimer = 0f;

                break;

            case ZombieState.Search:

                agent.speed = patrolSpeed;
                agent.stoppingDistance = 0.3f;

                searchTimer = 0f;
                MoveTo(lastKnownPosition);

                break;
        }
    }

    // =========================
    // PATROL
    // =========================

    void UpdatePatrol()
    {
        if (agent.pathPending)
            return;

        if (!agent.hasPath ||
            agent.remainingDistance <=
            agent.stoppingDistance + 0.1f)
        {
            patrolTimer += Time.deltaTime;

            if (patrolTimer >= patrolWaitTime)
            {
                patrolTimer = 0f;
                SetRandomPatrolPoint();
            }
        }
    }

    void SetRandomPatrolPoint()
    {
        for (int i = 0; i < 10; i++)
        {
            Vector2 random =
                Random.insideUnitCircle * patrolRadius;

            Vector3 point = patrolOrigin +
                new Vector3(random.x, 0f, random.y);

            if (NavMesh.SamplePosition(
                point,
                out NavMeshHit hit,
                2f,
                agent.areaMask))
            {
                agent.SetDestination(hit.position);
                return;
            }
        }
    }

    // =========================
    // INVESTIGATE
    // =========================

    void UpdateInvestigate()
    {
        if (agent.pathPending)
            return;

        if (!agent.hasPath ||
            agent.remainingDistance <=
            agent.stoppingDistance + 0.1f)
        {
            ChangeState(ZombieState.Search);
        }
    }

    // =========================
    // CHASE
    // =========================

    void UpdateChase()
    {
        if (canSeePlayer || canHearPlayer)
        {
            lastKnownPosition = player.position;
            lostTargetTimer = 0f;
        }
        else
        {
            lostTargetTimer += Time.deltaTime;
        }

        MoveTo(lastKnownPosition);

        if (lostTargetTimer >= loseTargetTime)
        {
            ChangeState(ZombieState.Search);
        }
    }

    // =========================
    // SEARCH
    // =========================

    void UpdateSearch()
    {
        if (agent.pathPending)
            return;

        if (!agent.hasPath ||
            agent.remainingDistance <=
            agent.stoppingDistance + 0.1f)
        {
            searchTimer += Time.deltaTime;

            transform.Rotate(
                0f,
                60f * Time.deltaTime,
                0f
            );

            if (searchTimer >= searchDuration)
            {
                ChangeState(ZombieState.Patrol);
            }
        }
    }

    // =========================
    // VISION
    // =========================

    bool CheckVision()
    {
        if (player == null)
            return false;

        float effectiveDistance = viewDistance;

        if (playerMovement != null &&
            playerMovement.IsCrouching)
        {
            effectiveDistance *=
                crouchVisionMultiplier;
        }

        Vector3 direction =
            player.position - transform.position;

        Vector3 flatDirection = direction;
        flatDirection.y = 0f;

        if (direction.magnitude > effectiveDistance)
            return false;

        if (Vector3.Angle(
            transform.forward,
            flatDirection) > viewAngle * 0.5f)
        {
            return false;
        }

        Vector3 eyePosition =
            transform.position +
            Vector3.up * eyeHeight;

        Vector3 targetPosition =
            player.position +
            Vector3.up * 1f;

        if (Physics.Linecast(
            eyePosition,
            targetPosition,
            obstacleMask,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    // =========================
    // HEARING
    // =========================

    bool CheckHearing()
    {
        if (player == null || playerNoise == null)
            return false;

        float noiseRadius =
            playerNoise.CurrentNoiseRadius;

        if (noiseRadius <= 0f)
            return false;

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        return distance <= noiseRadius;
    }

    // =========================
    // NAVIGATION
    // =========================

    void MoveTo(Vector3 destination)
    {
        if (NavMesh.SamplePosition(
            destination,
            out NavMeshHit hit,
            2f,
            agent.areaMask))
        {
            agent.SetDestination(hit.position);
        }
    }

    // =========================
    // ANIMATION
    // =========================

    void UpdateAnimation()
    {
        if (animator == null)
            return;

        float actualSpeed = agent.velocity.magnitude;
        float animationSpeed = 0f;

        if (actualSpeed > 0.1f)
        {
            animationSpeed =
                currentState == ZombieState.Chase
                ? 1f
                : 0.5f;
        }

        animator.SetFloat(
            "Speed",
            animationSpeed,
            0.15f,
            Time.deltaTime
        );
    }

    // =========================
    // GIZMOS
    // =========================

    void OnDrawGizmosSelected()
    {
        if (!showDetection)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            viewDistance
        );

        Vector3 leftDirection =
            Quaternion.Euler(
                0f, -viewAngle / 2f, 0f
            ) * transform.forward;

        Vector3 rightDirection =
            Quaternion.Euler(
                0f, viewAngle / 2f, 0f
            ) * transform.forward;

        Gizmos.color = Color.red;

        Gizmos.DrawRay(
            transform.position,
            leftDirection * viewDistance
        );

        Gizmos.DrawRay(
            transform.position,
            rightDirection * viewDistance
        );

        if (Application.isPlaying)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawWireSphere(
                patrolOrigin,
                patrolRadius
            );

            Gizmos.color = Color.magenta;

            Gizmos.DrawSphere(
                lastKnownPosition,
                0.2f
            );
        }
    }
}
