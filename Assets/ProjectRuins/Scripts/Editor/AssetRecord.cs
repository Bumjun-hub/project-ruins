using UnityEngine;

namespace ProjectRuins.Editor
{
    public enum AssetUse { Test, Production }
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
    }
}
