namespace ZAMERT
{
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections;
using System.ComponentModel;
using System.IO;
using UnityEditor;
using UnityEngine;
using System.Reflection;

[Flags]
[Serializable]
public enum DoorPermissionFlags
{
    None = 0,
    Checkpoints = 1,
    ExitGates = 2,
    Intercom = 4,
    AlphaWarhead = 8,
    ContainmentLevelOne = 16,
    ContainmentLevelTwo = 32,
    ContainmentLevelThree = 64,
    ArmoryLevelOne = 128,
    ArmoryLevelTwo = 256,
    ArmoryLevelThree = 512,
    ScpOverride = 1024,
    All = 65535,
}

[Flags]
[Serializable]
public enum ScpDamageType
{
    None = 0,
    Scp049 = 1,
    Scp0492 = 2,
    Scp096 = 4,
    Scp173 = 8,
    Scp939 = 16,
    All = Scp049 | Scp0492 | Scp096 | Scp173 | Scp939,
}

[Serializable]
public enum DoorType
{
    LCZ = 0,
    HCZ = 1,
    EZ = 2,
}

[Serializable]
public enum DoorDamageType
{
    None = 0,
}

[Flags]
[Serializable]
public enum ColliderActionType
{
	ModifyHealth = 1,
	GiveEffect = 2,
	SendMessage = 4,
	PlayAnimation = 8,
	SendCommand = 16,
	Warhead = 32,
	Explode = 64,
	PlayAudio = 128,
	CallGroovieNoise = 256,
	CallFunction = 512,
	DropItems = 1024,
	ModifyPrimitive = 2048,
	ControlSpeaker = 4096,
	ControlItemSpawner = 8192,
	PlayerLink = 16384,
}

[Flags]
[Serializable]
public enum CollisionType
{
	OnEnter = 1,
	OnStay = 2,
	OnExit = 4,
}

[Flags]
[Serializable]
public enum DetectType
{
	Pickup = 1,
	Player = 2,
	Projectile = 4
}

[Flags]
[Serializable]
public enum EffectFlag
{
	Disable = 1,
	Enable = 2,
	ModifyDuration = 4,
	ForceDuration = 8,
	ModifyIntensity = 16,
	ForceIntensity = 32
}

[Serializable]
public enum EffectType
{
	None,

	AmnesiaItems,

	AmnesiaVision,

	Asphyxiated,

	Bleeding,

	Blinded,

	Burned,

	Concussed,

	Corroding,

	Deafened,

	Decontaminating,

	Disabled,

	Ensnared,

	Exhausted,

	Flashed,

	Hemorrhage,

	Invigorated,

	BodyshotReduction,

	Poisoned,

	Scp207,

	Invisible,

	SinkHole,

	DamageReduction,

	MovementBoost,

	RainbowTaste,

	SeveredHands,

	Stained,

	Vitality,

	Hypothermia,

	Scp1853,

	CardiacArrest,

	InsufficientLighting,

	SoundtrackMute,

	SpawnProtected,

	Traumatized,

	AntiScp207,

	Scanned,

	PocketCorroding,

	SilentWalk,

	[Obsolete("Not functional in-game")]
	Marshmallow,

	Strangled,

	Ghostly,

	FogControl,

	Slowness,

	Scp1344,

	SeveredEyes,

	PitDeath,

	Blurred,

	[Obsolete("Only availaible for Christmas and AprilFools.")]
	BecomingFlamingo,

	[Obsolete("Only availaible for Christmas and AprilFools.")]
	Scp559,

	[Obsolete("Only availaible for Christmas and AprilFools.")]
	Scp956Target,

	[Obsolete("Only availaible for Christmas and AprilFools.")]
	Snowed,

	NightVision
}

[Flags]
[Serializable]
public enum TeleportInvokeType
{
	Enter = 1,
	Exit = 2,
	Collide = 4
}

[Flags]
[Serializable]
public enum DeadType
{
	Disappear = 1,
	GetRigidbody = 2,
	DynamicDisappearing = 4,
	Explode = 8,
	ResetHP = 16,
	PlayAnimation = 32,
	Warhead = 64,
	SendMessage = 128,
    DropItems = 256,
	SendCommand = 512,
	GiveEffect = 1024,
	PlayAudio = 2048,
	CallGroovieNoise = 4096,
	CallFunction = 8192,
	ModifyPrimitive = 16384,
	ControlSpeaker = 32768,
	ControlItemSpawner = 65536,
	PlayerLink = 131072,
}

[Flags]
[Serializable]
public enum WarheadActionType
{
	Start = 1,
	Stop = 2,
	Lock = 4,
	UnLock = 8,
	Disable = 16,
	Enable = 32
}

[Serializable]
public enum AnimationType
{
	Start,
	Stop,
	ModifyParameter
}

[Serializable]
public enum ParameterType
{
	Integer,
	Float,
	Bool,
	Trigger
}

[Serializable]
public enum MessageType
{
	Cassie,
	BroadCast,
	Hint
}

[Flags]
[Serializable]
public enum SendType
{
	Interactor = 1,
	AllExceptAboveOne = 2,
	Alive = 4,
	Spectators = 8
}

[Flags]
[Serializable]
public enum Scp914Mode
{
	Rough = 1,
	Coarse = 2,
	OneToOne = 4,
	Fine = 8,
	VeryFine = 16
}

[Flags]
[Serializable]
public enum IPActionType
{
	Disappear = 1,
	Explode = 2,
	PlayAnimation = 4,
	Warhead = 8,
	SendMessage = 16,
	DropItems = 32,
	SendCommand = 64,
	UpgradeItem = 128,
	GiveEffect = 256,
	PlayAudio = 512,
	CallGroovieNoise = 1024,
	CallFunction = 2048,
	ModifyPrimitive = 4096,
	ControlSpeaker = 8192,
	ControlItemSpawner = 16384,
	PlayerLink = 32768,
}

[Serializable]
public enum PlayerLinkTargetType
{
	Triggerer,
	All,
	Zone,
	Around,
}

[Serializable]
public enum ZoneFacility
{
	None = 0,
	LightContainment = 1,
	HeavyContainment = 2,
	Entrance = 3,
	Surface = 4,
	Other = 5,
}

[Flags]
[Serializable]
public enum LoopSpeakerAction
{
	Play = 1,
	Stop = 2,
	ChangeClip = 4,
	SetVolume = 8,
}

[Flags]
[Serializable]
public enum ItemSpawnerAction
{
	Spawn = 1,
	Stop = 2,
	Reset = 4,
}

[Flags]
[Serializable]
public enum PrimitiveModifyType
{
	Color = 1,
	Scale = 2,
	Visibility = 4,
}

[Flags]
[Serializable]
public enum PlayerCountTriggerMode
{
	OnReachThreshold = 1,
	OnDropBelowThreshold = 2,
}

[Flags]
[Serializable]
public enum DamageTriggerMode
{
	OnEnter = 1,
	OnStay = 2,
	OnExit = 4,
}

[Serializable]
public enum LuaEventType
{
	Spawned,
	Destroyed,
	Interacted,
	Denied,
	Searching,
	Picked,
	Damaged,
	Died,
	Entered,
	Stayed,
	Exited,
	ThresholdReached,
	ThresholdDropped,
	Tick,
	Custom,
}

[Serializable]
public enum LuaScriptSourceMode
{
	Inline,
	File,
}

[Flags]
[Serializable]
public enum InvokeType
{
	Searching = 1,
	Picked = 2
}

[Serializable]
public enum RoleTypeId : sbyte
{

	None = -1,

	Scp173,

	ClassD,

	Spectator,

	Scp106,

	NtfSpecialist,

	Scp049,

	Scientist,

	Scp079,

	ChaosConscript,

	Scp096,

	Scp0492,

	NtfSergeant,

	NtfCaptain,

	NtfPrivate,

	Tutorial,

	FacilityGuard,

	Scp939,

	CustomRole,

	ChaosRifleman,

	ChaosMarauder,

	ChaosRepressor,

	Overwatch,

	Filmmaker,

	Scp3114,

	Destroyed,

	Flamingo,

	AlphaFlamingo,

	ZombieFlamingo
}

public class PublicFunctions
{
	public static void ValidateCommonData(DTO dto)
	{
		if (dto == null || dto.LuaEvents == null)
			return;

		dto.LuaEvents.ForEach(x => x?.OnValidate());
	}

	public static string FindPath(GameObject mono)
    {
		if (mono == null)
			return "";
		return FindPath(mono.transform);
    }

	public static string FindPath(Transform transform)
	{
		if (transform == null)
			return "";

		if (transform.TryGetComponent<Schematic>(out _))
		{
			return "";
		}

		List<string> indices = new List<string>();
		while (transform.parent != null)
		{
			Transform parent = transform.parent;
			for (int i = 0; i < parent.childCount; i++)
			{
				if (parent.GetChild(i) == transform)
				{
					indices.Add(i.ToString());
					break;
				}
			}

			transform = parent;
			if (transform.TryGetComponent<Schematic>(out _))
				break;
		}

		return string.Join(" ", indices);
	}

	public static string FindNamePath(Transform transform)
	{
		if (transform == null)
			return "";

		List<string> names = new List<string>();
		while (transform != null && !transform.TryGetComponent<Schematic>(out _))
		{
			names.Add(transform.name.Replace("/", "\\/"));
			transform = transform.parent;
		}

		names.Reverse();
		return string.Join("/", names);
	}

	public static string[] SplitEscapedNamePath(string namePath)
	{
		if (string.IsNullOrEmpty(namePath))
			return null;

		List<string> segments = new List<string>();
		System.Text.StringBuilder current = new System.Text.StringBuilder();
		for (int i = 0; i < namePath.Length; i++)
		{
			char c = namePath[i];
			if (c == '\\' && i + 1 < namePath.Length && namePath[i + 1] == '/')
			{
				current.Append('/');
				i++;
				continue;
			}

			if (c == '/')
			{
				if (current.Length == 0)
					return null;
				segments.Add(current.ToString());
				current.Length = 0;
				continue;
			}

			current.Append(c);
		}

		if (current.Length == 0)
			return null;

		segments.Add(current.ToString());
		return segments.ToArray();
	}

	public static Transform FindByNamePath(Transform root, string namePath)
	{
		if (root == null || string.IsNullOrWhiteSpace(namePath))
			return null;

		string[] segments = SplitEscapedNamePath(namePath);
		if (segments == null)
			return null;

		Transform target = root;
		for (int i = 0; i < segments.Length; i++)
		{
			Transform next = null;
			for (int c = 0; c < target.childCount; c++)
			{
				Transform child = target.GetChild(c);
				if (child.name == segments[i])
				{
					next = child;
					break;
				}
			}

			if (next == null)
				return null;
			target = next;
		}

		return target;
	}

	public static void OnIDChange(int original, int New)
    {

		AMERTs.RemoveWhere(x => x == null);
		RemapIds(AMERTs, new Dictionary<int, int> { { original, New } });
	}

	public static void RemapIds(IEnumerable<FakeMono> monos, Dictionary<int, int> map)
	{
		if (monos == null || map == null || map.Count == 0)
			return;

		HashSet<object> visited = new HashSet<object>();
		foreach (FakeMono mono in new List<FakeMono>(monos))
		{
			if (mono == null)
				continue;
			RemapIds(mono._data, map, visited);
			RemapIds(mono._ScriptValueData, map, visited);
		}
	}

	private static void RemapInt(ref int id, Dictionary<int, int> map)
	{
		if (map.TryGetValue(id, out int New))
			id = New;
	}

	private static void RemapValue(ScriptValue scriptValue, Dictionary<int, int> map)
	{
		if (scriptValue == null || scriptValue.value == null || scriptValue.value is DValue)
			return;

		if (scriptValue.value is Integer integer)
			RemapInt(ref integer.Value, map);
		else if (scriptValue.value is Array array)
		{
			for (int i = 0; array.Values != null && i < array.Values.Length; i++)
				RemapValue(array.Values[i], map);
		}
		else
			Debug.LogWarning("ZAMERT: a script value of type " + scriptValue.ValueType + " references a Groovy Noise, Speaker or Spawner by id and cannot be remapped automatically.");
	}

	private static void RemapIds(object obj, Dictionary<int, int> map, HashSet<object> visited)
	{
		if (obj == null)
			return;

		Type type = obj.GetType();
		if (type.IsPrimitive || type.IsEnum || obj is string || obj is UnityEngine.Object)
			return;
		if (!type.IsValueType && !visited.Add(obj))
			return;

		if (obj is IList list)
		{
			foreach (object item in list)
				RemapIds(item, map, visited);
			return;
		}

		if (obj is CGNModule cgn)
			RemapInt(ref cgn.GroovieNoiseId, map);
		else if (obj is FCGNModule fcgn)
			RemapValue(fcgn.GroovieNoiseId, map);
		else if (obj is GMDTO gm)
		{
			for (int i = 0; gm.Targets != null && i < gm.Targets.Count; i++)
			{
				int id = gm.Targets[i];
				RemapInt(ref id, map);
				gm.Targets[i] = id;
			}
		}
		else if (obj is FGMDTO fgm)
			RemapValue(fgm.Targets, map);
		else if (obj is CNTDTO counter)
			RemapInt(ref counter.GroovyNoiseId, map);
		else if (obj is TMDTO timer)
			RemapInt(ref timer.GroovyNoiseId, map);
		else if (obj is LoopSpeakerControlModule speaker)
			RemapInt(ref speaker.TargetSpeakerCode, map);
		else if (obj is FLoopSpeakerControlModule fspeaker)
			RemapValue(fspeaker.TargetSpeakerCode, map);
		else if (obj is ItemSpawnerControlModule spawner)
			RemapInt(ref spawner.TargetSpawnerCode, map);
		else if (obj is FItemSpawnerControlModule fspawner)
			RemapValue(fspawner.TargetSpawnerCode, map);

		if (!(obj is DTO))
			return;

		foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
		{
			Type fieldType = field.FieldType;
			if (fieldType.IsPrimitive || fieldType.IsEnum || fieldType == typeof(string) || fieldType == typeof(ScriptValue) || typeof(UnityEngine.Object).IsAssignableFrom(fieldType))
				continue;
			RemapIds(field.GetValue(obj), map, visited);
		}
	}

	public static HashSet<FakeMono> AMERTs = new HashSet<FakeMono> { };

	public static string GetServerKeybindPreview(KeyCode keyCode)
	{
		return "ZAMERT - Interactable Object - " + keyCode;
	}
}
}
