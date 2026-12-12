
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(1000)]
public class PlayerWeaponGrip : MonoBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private GameObject baseballBat;
    [SerializeField] private AnimationClip gripClip;
    [SerializeField] private Transform rightHand;

    [Header("Debug")]
    [SerializeField] private bool isEquipped = false;

    public bool IsEquipped => isEquipped;

    private Transform[] fingers;
    private Quaternion[] gripRotations;
    private bool ready;

    private PlayerTakedown takedown;
    private PlayerCombat combat;

    private void Awake()
    {
        takedown = GetComponent<PlayerTakedown>();
        combat = GetComponent<PlayerCombat>();

        isEquipped = false;

        if (baseballBat)
            baseballBat.SetActive(false);

        if (!baseballBat || !gripClip || !rightHand)
        {
            Debug.LogError(
                "PlayerWeaponGrip: assign all three fields.", this
            );
            return;
        }

        var bones =
            new System.Collections.Generic.List<Transform>();

        foreach (Transform bone in
            rightHand.GetComponentsInChildren<Transform>(true))
        {
            string n = bone.name;

            if (n.StartsWith("RightHandIndex") ||
                n.StartsWith("RightHandMiddle") ||
                n.StartsWith("RightHandRing") ||
                n.StartsWith("RightHandPinky") ||
                n.StartsWith("RightHandThumb"))
            {
                bones.Add(bone);
            }
        }

        fingers = bones.ToArray();

        if (fingers.Length != 15)
        {
            Debug.LogError(
                "PlayerWeaponGrip: expected 15 finger bones, found "
                + fingers.Length, this
            );
            return;
        }

        GameObject copy = new GameObject("GripPoseSample");
        copy.SetActive(false);

        foreach (Transform child in transform)
            CopyHierarchy(child, copy.transform);

        gripClip.SampleAnimation(copy, 0f);

        gripRotations = new Quaternion[fingers.Length];

        for (int i = 0; i < fingers.Length; i++)
        {
            string path = fingers[i].name;
            Transform parent = fingers[i].parent;

            while (parent != transform && parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            Transform sampled = copy.transform.Find(path);

            if (!sampled)
            {
                Debug.LogError("Grip bone not found: " + path, this);
                Destroy(copy);
                return;
            }

            gripRotations[i] = sampled.localRotation;
        }

        Destroy(copy);
        ready = true;
    }

    private void Update()
    {

        if (combat != null && combat.isAttacking)
            return;

        if (!ready || Keyboard.current == null)
            return;

        // Prevent equipping during takedown.
        if (takedown != null &&
            takedown.isPerformingTakedown)
        {
            return;
        }

        if (Keyboard.current.qKey.wasPressedThisFrame)
        {
            isEquipped = !isEquipped;

            baseballBat.SetActive(isEquipped);
        }
    }

    private static void CopyHierarchy(
        Transform source, Transform parent)
    {
        Transform target =
            new GameObject(source.name).transform;

        target.SetParent(parent, false);
        target.localPosition = source.localPosition;
        target.localRotation = source.localRotation;
        target.localScale = source.localScale;

        foreach (Transform child in source)
            CopyHierarchy(child, target);
    }

    private void LateUpdate()
    {
        if (!ready ||
            !isEquipped ||
            !baseballBat.activeInHierarchy)
        {
            return;
        }

        for (int i = 0; i < fingers.Length; i++)
        {
            fingers[i].localRotation = gripRotations[i];
        }
    }
}
