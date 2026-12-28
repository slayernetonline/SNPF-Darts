// Stand-ins for VRChat SDK + UdonSharp APIs; signatures taken from a metadata dump of the real SDK DLLs and UdonSharpBehaviour.cs.
using System;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

namespace VRC.Udon.Common.Interfaces
{
    public enum NetworkEventTarget { All, Owner, Others, Self }
}

namespace VRC.SDKBase
{
    public partial class VRCPlayerApi
    {
        public bool isLocal;
        public string displayName;
        public int playerId;
        public enum TrackingDataType { Head, LeftHand, RightHand, Origin, AvatarRoot }
        public partial struct TrackingData { public Vector3 position; public Quaternion rotation; }
        public static VRCPlayerApi GetPlayerById(int id) => null;
        public bool IsUserInVR() => false;
        public Vector3 GetPosition() => Vector3.zero;
        public TrackingData GetTrackingData(TrackingDataType t) => default;
    }

    public static partial class Networking
    {
        public static VRCPlayerApi LocalPlayer => null;
        public static bool IsOwner(GameObject o) => true;
        public static void SetOwner(VRCPlayerApi p, GameObject o) { }
        public static double GetServerTimeInSeconds() => 0;
        public static double CalculateServerDeltaTime(double a, double b) => a - b;
    }

    public static partial class Utilities { public static bool IsValid(object o) => o != null; }

    public abstract partial class VRC_Pickup : MonoBehaviour
    {
        public bool pickupable;
        public bool DisallowTheft;
        public float proximity;
        public string InteractionText;
        public string UseText;
        public Transform ExactGun;
        public Transform ExactGrip;
        public PickupOrientation orientation;
        public AutoHoldMode AutoHold;
        public float ThrowVelocityBoostScale;
        public enum PickupOrientation { Any, Grip, Gun }
        public enum AutoHoldMode { AutoDetect, Sometimes, No, Yes }
        public enum PickupHand { None, Left, Right }
        public VRCPlayerApi currentPlayer => null;
        public bool IsHeld => false;
        public void Drop() { }
        public void PlayHaptics() { }
    }
}

namespace VRC.SDK3.Components
{
    public partial class VRCPickup : VRC_Pickup { public enum Version { Version_1_0, Version_1_1 } }
    public partial class VRCObjectSync : MonoBehaviour
    {
        public void SetKinematic(bool v) { }
        public void SetGravity(bool v) { }
        public void FlagDiscontinuity() { }
        public void Respawn() { }
    }
}

namespace VRC.SDK3.UdonNetworkCalling
{
    [AttributeUsage(AttributeTargets.Method)]
    public partial class NetworkCallableAttribute : Attribute { public NetworkCallableAttribute(int maxEventsPerSecond = 5) { } }
    public static partial class NetworkCalling { public static VRCPlayerApi CallingPlayer => null; public static bool InNetworkCall => false; }
}

namespace VRC.SDK3.Persistence
{
    public static partial class PlayerData
    {
        public enum State { Unchanged, Added, Removed, Changed, Restored }
        public partial struct Info { public State State; public string Key; }
        public static void SetUInt(string key, uint value) { }
        public static bool TryGetUInt(VRCPlayerApi player, string key, out uint value) { value = 0; return false; }
    }
}

namespace UdonSharp
{
    public enum BehaviourSyncMode { Any, None, NoVariableSync, Continuous, Manual }
    [AttributeUsage(AttributeTargets.Class)] public class UdonBehaviourSyncModeAttribute : Attribute { public UdonBehaviourSyncModeAttribute(BehaviourSyncMode m) { } }
    [AttributeUsage(AttributeTargets.Field)] public class UdonSyncedAttribute : Attribute { public UdonSyncedAttribute() { } }

    public abstract partial class UdonSharpBehaviour : MonoBehaviour
    {
        public void RequestSerialization() { }
        public void SendCustomEvent(string eventName) { }
        public void SendCustomEventDelayedSeconds(string eventName, float delaySeconds) { }
        public void SendCustomNetworkEvent(NetworkEventTarget target, string eventName) { }
        public void SendCustomNetworkEvent(NetworkEventTarget target, string eventName, object p0) { }
        public void SendCustomNetworkEvent(NetworkEventTarget target, string eventName, object p0, object p1) { }
        public void SendCustomNetworkEvent(NetworkEventTarget target, string eventName, object p0, object p1, object p2) { }
        public void SendCustomNetworkEvent(NetworkEventTarget target, string eventName, object p0, object p1, object p2, object p3) { }
        public void SendCustomNetworkEvent(NetworkEventTarget target, string eventName, object p0, object p1, object p2, object p3, object p4) { }
        public void SendCustomNetworkEvent(NetworkEventTarget target, string eventName, object p0, object p1, object p2, object p3, object p4, object p5) { }
        public void SendCustomNetworkEvent(NetworkEventTarget target, string eventName, object p0, object p1, object p2, object p3, object p4, object p5, object p6) { }
        public void SendCustomNetworkEvent(NetworkEventTarget target, string eventName, object p0, object p1, object p2, object p3, object p4, object p5, object p6, object p7) { }
        public virtual void Interact() { }
        public virtual void OnDrop() { }
        public virtual void OnPickup() { }
        public virtual void OnPickupUseDown() { }
        public virtual void OnPickupUseUp() { }
        public virtual void OnDeserialization() { }
        public virtual void OnPlayerJoined(VRCPlayerApi player) { }
        public virtual void OnPlayerLeft(VRCPlayerApi player) { }
        public virtual void OnOwnershipTransferred(VRCPlayerApi player) { }
#if VRC_ENABLE_PLAYER_PERSISTENCE
        public virtual void OnPlayerRestored(VRCPlayerApi player) { }
        public virtual void OnPlayerDataUpdated(VRCPlayerApi player, VRC.SDK3.Persistence.PlayerData.Info[] infos) { }
#endif
    }
}
