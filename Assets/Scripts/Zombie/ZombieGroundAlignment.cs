using UnityEngine;

public class ZombieGroundAlignment : MonoBehaviour
{
    [Header("Ground Settings")]
    public LayerMask groundMask;
    public float groundOffset = 0.02f;
    public float alignmentSpeed = 5f;

    [Header("Debug")]
    public bool isDead;
    public bool isAligned;

    private Animator animator;
    private SkinnedMeshRenderer[] renderers;
    private Mesh bakedMesh;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();

        renderers =
            GetComponentsInChildren<SkinnedMeshRenderer>();

        bakedMesh = new Mesh();
    }

    void LateUpdate()
    {
        if (animator == null || isAligned)
            return;

        isDead = animator.GetBool("IsDead");

        if (!isDead)
            return;

        AlignToGround();
    }

    void AlignToGround()
    {
        Vector3 rayOrigin =
            transform.position + Vector3.up * 3f;

        if (!Physics.Raycast(
            rayOrigin,
            Vector3.down,
            out RaycastHit hit,
            10f,
            groundMask,
            QueryTriggerInteraction.Ignore))
        {
            return;
        }

        float lowestPoint = float.PositiveInfinity;

        foreach (SkinnedMeshRenderer meshRenderer
                 in renderers)
        {
            if (meshRenderer.sharedMesh == null)
                continue;

            meshRenderer.BakeMesh(bakedMesh);

            foreach (Vector3 vertex in bakedMesh.vertices)
            {
                Vector3 worldVertex =
                    meshRenderer.transform.TransformPoint(
                        vertex
                    );

                lowestPoint = Mathf.Min(
                    lowestPoint,
                    worldVertex.y
                );
            }
        }

        if (float.IsInfinity(lowestPoint))
            return;

        float correction =
            hit.point.y + groundOffset - lowestPoint;

        if (Mathf.Abs(correction) < 0.005f)
        {
            isAligned = true;
            return;
        }

        float movement = Mathf.MoveTowards(
            0f,
            correction,
            alignmentSpeed * Time.deltaTime
        );

        transform.position += Vector3.up * movement;
    }

    void OnDestroy()
    {
        if (bakedMesh != null)
            Destroy(bakedMesh);
    }
}
