using UnityEngine;

public sealed class MobileCharacterVisualSettings : MonoBehaviour
{
    [SerializeField] private float bodySize = 1.75f;
    [SerializeField] private float mountSize = 3.3f;
    [SerializeField] private Vector2 mountSeat = new(.5f, .48f);
    [SerializeField] private string mountArt = "Mobile/Expedition/Mounts/ThuyenMa-LienDai";

    private static MobileCharacterVisualSettings shared;
    internal static MobileCharacterVisualSettings Shared =>
        shared ??= GameResources.Load<GameObject>("Mobile/Characters/CharacterVisualSettings").GetComponent<MobileCharacterVisualSettings>();

    internal float BodySize => bodySize;
    internal float MountSize => mountSize;
    internal Vector2 MountSeat => mountSeat;
    internal string MountArt => mountArt;
}