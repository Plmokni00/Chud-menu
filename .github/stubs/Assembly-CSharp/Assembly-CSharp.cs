public class BetterDayNightManager : global::UnityEngine.MonoBehaviour
{
    public void ClearFixedWeather(bool forceUpdate = false) => throw null;
    public void ClearTimeOfDay(bool forceUpdate = false) => throw null;
    public void SetFixedWeather(global::BetterDayNightManager.WeatherType weather, bool forceUpdate = false) => throw null;
    public void SetTimeOfDay(int timeIndex, bool forceUpdate = false) => throw null;
    public static volatile global::BetterDayNightManager instance;
    public double[] timeOfDayRange { get => throw null; }
    public void UpdateTimeOfDay(bool forceUpdate = false) => throw null;
    public string[] dayNightLightmapNames;
    public int currentTimeIndex;
    public int currentWeatherIndex;
    public global::BetterDayNightManager.WeatherType[] weatherCycle;
    public bool overrideWeather;
    public global::BetterDayNightManager.WeatherType overrideWeatherType;
    public global::TimeSettings currentSetting;
    public enum WeatherType : int
    {
        None = 0,
        Raining = 1,
    }
}
public enum TimeSettings : int
{
    Static = 0,
    Normal = 1,
}
public class BodyDockPositions : global::UnityEngine.MonoBehaviour
{
    public void RefreshTransferrableItems() => throw null;
}
public class BuilderPiece : global::UnityEngine.MonoBehaviour
{
    public bool isBuiltIntoTable;
}
public class BuilderRenderer : global::MonoBehaviourPostTick
{
    public void Show(bool show) => throw null;
}
public class ControllerInputPoller : global::UnityEngine.MonoBehaviour
{
    public static volatile global::ControllerInputPoller instance;
    public float leftControllerIndexFloat;
    public global::UnityEngine.Vector2 leftControllerPrimary2DAxis;
    public bool leftControllerPrimaryButton;
    public bool leftControllerSecondaryButton;
    public bool leftGrab;
    public float rightControllerIndexFloat;
    public global::UnityEngine.Vector2 rightControllerPrimary2DAxis;
    public bool rightControllerPrimaryButton;
    public bool rightControllerSecondaryButton;
    public bool rightGrab;
}
public static class EnumUtilExt
{
    public static string GetName<TEnum>(this TEnum e) => throw null;
}
public class GTPlayerStats : global::MonoBehaviourPostTick
{
}
public enum GTZone : int
{
}
public class GorillaFriendCollider : global::UnityEngine.MonoBehaviour
{
    public global::System.Collections.Generic.List<global::GorillaFriendCollider.TouchingPlayerInfo> playerIDsCurrentlyTouching;
    public struct TouchingPlayerInfo
    {
        public string UserID { get => throw null; }
        public float EnteredTime { get => throw null; }
    }
}
public class GorillaGameManager : global::Photon.Pun.MonoBehaviourPunCallbacks
{
    public virtual void HitPlayer(global::NetPlayer player) => throw null;
    public float fastJumpLimit;
    public float fastJumpMultiplier;
    public static global::GorillaGameManager instance { get => throw null; }
}
public class GorillaPaintbrawlManager : global::GorillaGameManager
{
    public override void HitPlayer(global::NetPlayer player) => throw null;
}
public class GorillaPlayerLineButton : global::UnityEngine.MonoBehaviour
{
    public bool isOn;
    public enum ButtonType : int
    {
        Toxicity = 2,
        Mute = 3,
    }
}
public class GorillaPlayerScoreboardLine : global::UnityEngine.MonoBehaviour
{
    public void PressButton(bool isOn, global::GorillaPlayerLineButton.ButtonType buttonType) => throw null;
    public global::NetPlayer linePlayer;
    public global::GorillaPlayerLineButton muteButton;
    public global::GorillaPlayerLineButton reportButton;
}
public class GorillaQuitBox : global::GorillaTriggerBox
{
}
public class GorillaScoreboardTotalUpdater : global::UnityEngine.MonoBehaviour
{
    public static readonly global::System.Collections.Generic.List<global::GorillaPlayerScoreboardLine> allScoreboardLines;
}
public class GorillaSurfaceOverride : global::UnityEngine.MonoBehaviour
{
    public int overrideIndex;
}
public class GorillaTagManager : global::GorillaGameManager
{
    public virtual void AddInfectedPlayer(global::NetPlayer infectedPlayer, bool withTagStop = true) => throw null;
    public bool IsInfected(global::NetPlayer player) => throw null;
    public global::System.Collections.Generic.List<global::NetPlayer> currentInfected;
    public global::NetPlayer currentIt;
    public bool isCurrentlyTag;
}
public class GorillaTagger : global::UnityEngine.MonoBehaviour
{
    public static global::GorillaTagger Instance { get => throw null; }
    public void StartVibration(bool forLeftController, float amplitude, float duration) => throw null;
    public global::UnityEngine.Transform leftHandTransform;
    public global::Photon.Voice.Unity.Recorder myRecorder { get => throw null; }
    public global::NetworkView myVRRig { get => throw null; }
    public global::UnityEngine.Transform rightHandTransform;
    public global::UnityEngine.GameObject rightHandTriggerCollider;
    public global::UnityEngine.GameObject thirdPersonCamera;
}
public class TransformFollow : global::UnityEngine.MonoBehaviour
{
}
public class GorillaTriggerBox : global::UnityEngine.MonoBehaviour
{
}
public class HoldableObject : global::UnityEngine.MonoBehaviour
{
}
public class MonkeAgent : global::UnityEngine.MonoBehaviour
{
}
public class MonoBehaviourPostTick : global::UnityEngine.MonoBehaviour
{
}
public class NetPlayer
{
    public virtual int ActorNumber { get => throw null; }
    public global::Photon.Realtime.Player GetPlayerRef() => throw null;
    public virtual bool IsLocal { get => throw null; }
    public virtual string NickName { get => throw null; }
    public virtual string UserId { get => throw null; }
}
public enum NetSystemState : int
{
    Idle = 2,
}
public class NetworkSystem : global::UnityEngine.MonoBehaviour
{
    public virtual string GetMyNickName() => throw null;
    public static global::NetworkSystem Instance;
    public global::NetPlayer LocalPlayer { get => throw null; }
    public virtual global::System.Threading.Tasks.Task ReturnToSinglePlayer() => throw null;
    public virtual bool SessionIsPrivate { get => throw null; }
    public global::NetSystemState netState { get => throw null; }
}
public class NetworkView : global::UnityEngine.MonoBehaviour
{
    public void SendRPC(string method, global::Photon.Pun.RpcTarget target, params object[] parameters) => throw null;
}
public class ObjectPools : global::UnityEngine.MonoBehaviour
{
    public global::UnityEngine.GameObject Instantiate(global::UnityEngine.GameObject obj, global::UnityEngine.Vector3 position, global::UnityEngine.Quaternion rotation, float scale, bool setActive = true) => throw null;
    public static global::ObjectPools instance;
}
public class PlayerColoredCosmetic : global::UnityEngine.MonoBehaviour
{
}
public class ProjectileWeapon : global::TransferrableObject
{
}
public class Slingshot : global::ProjectileWeapon
{
    public global::UnityEngine.Transform center;
}
public interface IHoldableObject
{
}
public class SoundBankPlayer : global::UnityEngine.MonoBehaviour
{
}
public class SnowballThrowable : global::HoldableObject
{
    public global::SoundBankPlayer pickupSoundBankPlayer;
    public global::System.Collections.Generic.List<int> matDataIndexes;
    public virtual void DropItemCleanup() => throw null;
    public bool IsMine() => throw null;
}
public class SnowballGrabZone : global::HoldableObject
{
    public int materialIndex;
}
public class SnowballMaker : global::MonoBehaviourPostTick
{
    public static global::SnowballMaker leftHandInstance { get => throw null; }
    public static global::SnowballMaker rightHandInstance { get => throw null; }
    public bool TryCreateSnowball(int materialIndex, out global::SnowballThrowable result) => throw null;
}
public class EquipmentInteractor : global::UnityEngine.MonoBehaviour
{
    public static volatile global::EquipmentInteractor instance;
    public global::IHoldableObject leftHandHeldEquipment;
    public global::IHoldableObject rightHandHeldEquipment;
}
public class PhotonEvent
{
    public void RaiseOthers(params object[] args) => throw null;
}
public class RubberDuckEvents : global::UnityEngine.MonoBehaviour
{
    public global::PhotonEvent Activate;
}
public class GorillaVelocityTracker : global::UnityEngine.MonoBehaviour
{
    public global::UnityEngine.Vector3 GetAverageVelocity(bool worldSpace = false, float maxTimeFromPast = 0.15f, bool doMagnitudeCheck = false) => throw null;
}
public class SinglePool
{
}
public class SlingshotProjectile : global::UnityEngine.MonoBehaviour
{
    public global::NetPlayer projectileOwner;
}
public class TransferrableObject : global::HoldableObject
{
    public virtual bool IsMyItem() => throw null;
}
public class GorillaIK : global::UnityEngine.MonoBehaviour
{
    public global::UnityEngine.Transform headBone;
    public global::UnityEngine.Transform leftUpperArm;
    public global::UnityEngine.Transform rightUpperArm;
    public global::UnityEngine.Quaternion initialUpperLeft;
    public global::UnityEngine.Quaternion initialLowerLeft;
    public global::UnityEngine.Quaternion initialUpperRight;
    public global::UnityEngine.Quaternion initialLowerRight;
    public bool usingUpdatedIK;
}
public class VRMap
{
    public void MapMine(float ratio, global::UnityEngine.Transform playerOffsetTransform) => throw null;
    public virtual void LerpFinger(float lerpValue, bool isOther) => throw null;
    public virtual void MapMyFinger(float lerpValue) => throw null;
    public float calcT;
    public global::UnityEngine.Transform rigTarget;
    public global::UnityEngine.Vector3 trackingPositionOffset;
}
public class VRMapIndex : global::VRMap
{
    public override void MapMyFinger(float lerpValue) => throw null;
}
public class VRMapMiddle : global::VRMap
{
    public override void MapMyFinger(float lerpValue) => throw null;
}
public class VRMapThumb : global::VRMap
{
    public override void MapMyFinger(float lerpValue) => throw null;
}
public class VRRig : global::UnityEngine.MonoBehaviour
{
    public global::NetPlayer Creator { get => throw null; }
    public void InitializeNoobMaterialLocal(float red, float green, float blue) => throw null;
    public global::UnityEngine.Vector3 LatestVelocity() => throw null;
    public static global::VRRig LocalRig { get => throw null; }
    public void RefreshCosmetics() => throw null;
    public global::BodyDockPositions myBodyDockPositions;
    public void PlayHandTapLocal(int audioClipIndex, bool isLeftHand, float tapVolume) => throw null;
    public void UpdateName() => throw null;
    public global::GorillaNetworking.CosmeticsController.CosmeticSet cosmeticSet;
    public global::GorillaNetworking.CosmeticsController.CosmeticSet mergedSet;
    public global::GorillaNetworking.CosmeticItemRegistry cosmeticsObjectRegistry;
    public global::VRMap head;
    public global::UnityEngine.Vector3 headBodyOffset;
    public global::UnityEngine.GameObject headMesh;
    public bool isLocal { get => throw null; }
    public bool isOfflineVRRig;
    public global::VRMap leftHand;
    public global::UnityEngine.Transform leftHandTransform;
    public global::VRMapIndex leftIndex;
    public global::VRMapMiddle leftMiddle;
    public global::VRMapThumb leftThumb;
    public float lerpValueFingers;
    public global::UnityEngine.SkinnedMeshRenderer mainSkin;
    public global::UnityEngine.Color playerColor;
    public global::UnityEngine.Transform playerOffsetTransform;
    public global::TMPro.TextMeshPro playerText1;
    public global::VRMap rightHand;
    public global::UnityEngine.Transform rightHandTransform;
    public global::VRMapIndex rightIndex;
    public global::VRMapMiddle rightMiddle;
    public global::VRMapThumb rightThumb;
    public float scaleFactor { get => throw null; }
}
public class VRRigCache : global::UnityEngine.MonoBehaviour
{
    public static global::System.Collections.Generic.IReadOnlyList<global::VRRig> ActiveRigs { get => throw null; }
}
public class WaterSplashEffect : global::UnityEngine.MonoBehaviour
{
    public void PlayEffect(bool isBigSplash, bool isEntry, float scale, global::GorillaLocomotion.Swimming.WaterVolume volume = default) => throw null;
}
public class ZoneManagement : global::UnityEngine.MonoBehaviour
{
    public global::System.Collections.Generic.List<global::GTZone> activeZones;
    public static global::ZoneManagement instance;
}

namespace GorillaGameModes
{
    public class GameMode : global::UnityEngine.MonoBehaviour
    {
        public static void ReportTag(global::NetPlayer player) => throw null;
    }
}

namespace GorillaLocomotion
{
    public class GTPlayer : global::UnityEngine.MonoBehaviour
    {
        public void AddForce(global::UnityEngine.Vector3 force, global::UnityEngine.ForceMode mode) => throw null;
        public global::UnityEngine.Transform GetControllerTransform(bool isLeftHand) => throw null;
        public static global::GorillaLocomotion.GTPlayer Instance { get => throw null; }
        public bool IsHandTouching(bool isLeftHand) => throw null;
        public global::GorillaVelocityTracker GetInteractPointVelocityTracker(bool isLeftHand) => throw null;
        public void SetGravityOverride(global::UnityEngine.Object caller, global::System.Action<global::GorillaLocomotion.GTPlayer> gravityFunction) => throw null;
        public void TeleportTo(global::UnityEngine.Vector3 position, global::UnityEngine.Quaternion rotation, bool keepVelocity = false, bool center = false) => throw null;
        public void UnsetGravityOverride(global::UnityEngine.Object caller) => throw null;
        public global::UnityEngine.CapsuleCollider bodyCollider;
        public global::UnityEngine.Vector3 AveragedVelocity { get => throw null; }
        public bool BodyOnGround { get => throw null; }
        public bool disableMovement;
        public global::UnityEngine.SphereCollider headCollider;
        public float jumpMultiplier { get => throw null; set { } }
        public global::UnityEngine.LayerMask locomotionEnabledLayers;
        public global::UnityEngine.Camera mainCamera;
        public float maxJumpSpeed;
        public global::UnityEngine.Rigidbody playerRigidBody { get => throw null; }
        public float scale { get => throw null; }
        public global::GorillaLocomotion.Swimming.WaterParameters waterParams;
    }
    public class GTPlayerTransform : global::GorillaTag.Gravity.MonkeGravityController
    {
        public static void ApplyRotationOverride(in global::UnityEngine.Quaternion rotation, int frameTime) => throw null;
        public static global::UnityEngine.Quaternion BodyRotation { get => throw null; }
    }
}

namespace GorillaLocomotion.Swimming
{
    public class WaterParameters : global::UnityEngine.ScriptableObject
    {
        public global::UnityEngine.GameObject splashEffect;
    }
    public class WaterVolume : global::GorillaTag.GuidedRefs.BaseGuidedRefTargetMono
    {
    }
}

namespace GorillaNetworking
{
    public class CosmeticItemRegistry
    {
        public CosmeticItemRegistry(global::VRRig _rig) { }
        public bool TryGetLoaded(string itemName, out global::GorillaNetworking.CosmeticItemInstance cosmeticItemInstance) => throw null;
    }
    public class CosmeticItemInstance
    {
        public global::System.Collections.Generic.List<global::UnityEngine.GameObject> leftObjects;
        public global::System.Collections.Generic.List<global::UnityEngine.GameObject> rightObjects;
        public global::System.Collections.Generic.List<global::UnityEngine.GameObject> objects;
        public global::System.Collections.Generic.List<global::UnityEngine.GameObject> holdableObjects;
    }
    public class CosmeticsController : global::UnityEngine.MonoBehaviour
    {
        public void ApplyCosmeticItemToSet(global::GorillaNetworking.CosmeticsController.CosmeticSet set, global::GorillaNetworking.CosmeticsController.CosmeticItem newItem, bool isLeftHand, bool applyToPlayerPrefs) => throw null;
        public global::GorillaNetworking.CosmeticsController.CosmeticItem GetItemFromDict(string itemID) => throw null;
        public void RefreshWardrobesAfterUnlockChange() => throw null;
        public void UnlockItem(string itemIdToUnlock, bool relock = false) => throw null;
        public void UpdateWornCosmetics(bool sync) => throw null;
        public global::System.Collections.Generic.List<global::GorillaNetworking.CosmeticsController.CosmeticItem> allCosmetics { get => throw null; set { } }
        public global::GorillaNetworking.CosmeticsController.CosmeticSet currentWornSet;
        public static volatile global::GorillaNetworking.CosmeticsController instance;
        public global::GorillaNetworking.CosmeticsController.CosmeticItem nullItem;
        public global::GorillaNetworking.CosmeticsController.CosmeticSet tryOnSet;
        public global::System.Collections.Generic.List<global::GorillaNetworking.CosmeticsController.CosmeticItem> unlockedCosmetics;
        public bool allCosmeticsDict_isInitialized { get => throw null; }
        public bool v2_allCosmeticsInfoAssetRef_isLoaded { get => throw null; }
        public enum CosmeticCategory : int
        {
            Face = 3,
            Paw = 4,
            Set = 24,
            Collectable = 25,
        }
        public struct CosmeticItem
        {
            public string[] bundledItems;
            public int cost;
            public bool isNullItem;
            public global::GorillaNetworking.CosmeticsController.CosmeticCategory itemCategory;
            public string itemName;
            public string displayName;
        }
        public class CosmeticSet
        {
            public CosmeticSet() { }
            public void ClearSet(global::GorillaNetworking.CosmeticsController.CosmeticItem nullItem) => throw null;
            public global::GorillaNetworking.CosmeticsController.CosmeticItem[] items;
        }
    }
    public class GorillaComputer : global::UnityEngine.MonoBehaviour
    {
        public global::GorillaNetworking.GorillaNetworkJoinTrigger GetJoinTriggerForZone(string zone) => throw null;
        public void OnGroupJoinButtonPress(int mapJoinIndex, global::GorillaFriendCollider chosenFriendJoinCollider) => throw null;
        public global::GorillaFriendCollider friendJoinCollider;
        public int groupMapJoinIndex;
        public static volatile global::GorillaNetworking.GorillaComputer instance;
        public global::System.Collections.Generic.Dictionary<string, global::GorillaNetworking.GorillaNetworkJoinTrigger> primaryTriggersByZone;
    }
    public class GorillaNetworkJoinTrigger : global::GorillaTriggerBox
    {
    }
    public class GorillaServer : global::UnityEngine.MonoBehaviour
    {
    }
    public enum JoinType : int
    {
        Solo = 0,
    }
    public class PhotonNetworkController : global::UnityEngine.MonoBehaviour
    {
        public void AttemptToJoinPublicRoom(global::GorillaNetworking.GorillaNetworkJoinTrigger triggeredTrigger, global::GorillaNetworking.JoinType roomJoinType = (global::GorillaNetworking.JoinType)(0), global::System.Collections.Generic.List<(string, string)> additionalCustomProperties = default, bool filterSubscribed = false) => throw null;
        public void AttemptToJoinSpecificRoom(string roomID, global::GorillaNetworking.JoinType roomJoinType) => throw null;
        public static volatile global::GorillaNetworking.PhotonNetworkController Instance;
        public global::GorillaNetworking.GorillaNetworkJoinTrigger currentJoinTrigger;
        public global::GorillaNetworking.GorillaNetworkJoinTrigger privateTrigger;
        public bool disableAFKKick;
    }
}

namespace GorillaTag.Cosmetics
{
    public class BackpackGrabbableCosmetic : global::HoldableObject
    {
        public int materialIndex;
    }
    public class ThrowableHoldableCosmetic : global::TransferrableObject
    {
    }
}

namespace GorillaTag.Gravity
{
    public class MonkeGravityController : global::UnityEngine.MonoBehaviour
    {
    }
}

namespace GorillaTag.GuidedRefs
{
    public class BaseGuidedRefTargetMono : global::UnityEngine.MonoBehaviour
    {
    }
}

namespace GorillaTagScripts
{
    public class BuilderTable : global::UnityEngine.MonoBehaviour
    {
        public const global::GTZone BUILDER_ZONE = (global::GTZone)(18);
        public static bool TryGetBuilderTableForZone(global::GTZone zone, out global::GorillaTagScripts.BuilderTable table) => throw null;
        public global::BuilderRenderer builderRenderer;
        public global::System.Collections.Generic.List<global::BuilderPiece> pieces;
    }
    public class SubscriptionManager : global::UnityEngine.MonoBehaviour
    {
    }
}
