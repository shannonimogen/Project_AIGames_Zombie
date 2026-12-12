
using UnityEngine;

[RequireComponent(typeof(CapsuleCollider))]
[DefaultExecutionOrder(1100)]
public class ZombieCorpseCollider : MonoBehaviour
{
    [Header("Corpse Settings")]
    public float torsoRadius = 0.28f;
    public float legRadius = 0.13f;
    public float armRadius = 0.10f;
    public float headRadius = 0.15f;

    [Header("Debug")]
    public bool corpseColliderActive;

    private Animator animator;
    private CapsuleCollider aliveCollider;
    private ZombieGroundAlignment groundAlignment;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        aliveCollider = GetComponent<CapsuleCollider>();
        groundAlignment = GetComponent<ZombieGroundAlignment>();

        corpseColliderActive = false;
    }

    void LateUpdate()
    {
        if (corpseColliderActive || animator == null)
            return;

        if (!animator.GetBool("IsDead"))
            return;

        if (groundAlignment != null &&
            groundAlignment.enabled &&
            !groundAlignment.isAligned)
            return;

        CreateCorpseColliders();
    }

    void CreateCorpseColliders()
    {
        if (!animator.isHuman)
        {
            Debug.LogWarning(
                "Corpse collider requires a Humanoid Avatar.",
                this
            );
            corpseColliderActive = true;
            return;
        }

        Transform hips = GetBone(HumanBodyBones.Hips);
        Transform head = GetBone(HumanBodyBones.Head);

        if (hips == null || head == null)
        {
            Debug.LogWarning("Corpse bones missing.", this);
            corpseColliderActive = true;
            return;
        }

        // Main body
        CreateCapsule(
            "Corpse_Torso",
            HumanBodyBones.Hips,
            HumanBodyBones.Neck,
            torsoRadius
        );

        // Head
        GameObject headObject = new GameObject("Corpse_Head");
        headObject.layer = gameObject.layer;
        headObject.transform.SetParent(transform, false);
        headObject.transform.position = head.position;

        SphereCollider headCollider =
            headObject.AddComponent<SphereCollider>();

        headCollider.radius = headRadius /
            Mathf.Max(0.001f,
            Mathf.Abs(headObject.transform.lossyScale.x));

        // Left leg
        CreateCapsule(
            "Corpse_LeftThigh",
            HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg,
            legRadius
        );

        CreateCapsule(
            "Corpse_LeftShin",
            HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.LeftFoot,
            legRadius
        );

        // Right leg
        CreateCapsule(
            "Corpse_RightThigh",
            HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg,
            legRadius
        );

        CreateCapsule(
            "Corpse_RightShin",
            HumanBodyBones.RightLowerLeg,
            HumanBodyBones.RightFoot,
            legRadius
        );

        // Left arm
        CreateCapsule(
            "Corpse_LeftUpperArm",
            HumanBodyBones.LeftUpperArm,
            HumanBodyBones.LeftLowerArm,
            armRadius
        );

        CreateCapsule(
            "Corpse_LeftForearm",
            HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftHand,
            armRadius
        );

        // Right arm
        CreateCapsule(
            "Corpse_RightUpperArm",
            HumanBodyBones.RightUpperArm,
            HumanBodyBones.RightLowerArm,
            armRadius
        );

        CreateCapsule(
            "Corpse_RightForearm",
            HumanBodyBones.RightLowerArm,
            HumanBodyBones.RightHand,
            armRadius
        );

        // Disable the original standing collider.
        aliveCollider.enabled = false;

        corpseColliderActive = true;
    }

    Transform GetBone(HumanBodyBones bone)
    {
        return animator.GetBoneTransform(bone);
    }

    void CreateCapsule(
        string objectName,
        HumanBodyBones startBone,
        HumanBodyBones endBone,
        float radius)
    {
        Transform start = GetBone(startBone);
        Transform end = GetBone(endBone);

        if (start == null || end == null)
            return;

        Vector3 direction =
            end.position - start.position;

        float distance = direction.magnitude;

        if (distance < 0.001f)
            return;

        GameObject part = new GameObject(objectName);

        part.layer = gameObject.layer;

        part.transform.SetParent(transform, false);

        part.transform.position =
            (start.position + end.position) * 0.5f;

        part.transform.rotation =
            Quaternion.FromToRotation(
                Vector3.up,
                direction.normalized
            );

        CapsuleCollider capsule =
            part.AddComponent<CapsuleCollider>();

        Vector3 scale = part.transform.lossyScale;

        float radialScale = Mathf.Max(
            0.001f,
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.z)
        );

        float heightScale = Mathf.Max(
            0.001f,
            Mathf.Abs(scale.y)
        );

        capsule.direction = 1;
        capsule.isTrigger = false;
        capsule.radius = radius / radialScale;

        capsule.height = Mathf.Max(
            capsule.radius * 2f,
            (distance + radius * 2f) / heightScale
        );
    }
}
