using UnityEngine;

namespace ProjectRuins.Editor
{
    public enum AssetUse { Test, Production }
    public enum TripoTarget { None, Car, Tree, Shop, Apartment }
    public enum PivotPlacement { GroundCenter, Center }

    // The record's .meta GUID identifies it independently of its path or display name.
    public sealed class AssetRecord : ScriptableObject
    {
        public GameObject model;
        public AssetUse usage;
        public string purpose;
        [TextArea] public string source;
        [TextArea] public string rights;
        [Tooltip("Width X, height Y, depth Z in metres. Use independent design dimensions.")]
        public Vector3 expectedSize;
        public PivotPlacement pivot;

        [Header("EP.01 / Tripo")]
        public TripoTarget tripoTarget;
        [HideInInspector] public string modelId;
        [HideInInspector] public string creator;
        [HideInInspector] public string createdOn;
        [HideInInspector] public bool videoRightsChecked;
        [HideInInspector] public bool buildRightsChecked;
        [HideInInspector] public int floors;
    }
}
