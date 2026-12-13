using Interactables.Interobjects.DoorUtils;
using LabApi.Features.Wrappers;
using LabApi.Events.Handlers;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.ServerEvents;
using MapGeneration;
using ProjectMER.Features.Serializable;
using System.Linq;
using UnityEngine;

namespace ZAMERT
{

public class CustomDoor : ZAMERTInteractable
{
    public new CDDTO Base { get; set; }

    public Animator Animator { get; private set; }

    public Door Door { get; private set; }

    protected void Start()
    {
        Base = base.Base as CDDTO;
        if (!ZAMERTPlugin.Singleton.CustomDoors.Contains(this))
            ZAMERTPlugin.Singleton.CustomDoors.Add(this);

        Transform animatorTransform = ZAMERTEventHandlers.FindObjectWithPath(OSchematic.transform, Base.Animator);
        if (animatorTransform == null || !animatorTransform.TryGetComponent(out Animator animator))
        {
            ZAMERTLogger.Warn("CustomDoor animator was not found for " + gameObject.name + " in schematic " + OSchematic.Name + ".");
            return;
        }

        Animator = animator;

        SerializableDoor serializableDoor = new SerializableDoor()
        {
            DoorType = (ProjectMER.Features.Enums.DoorType)(int)Base.DoorType,
            RequiredPermissions = Base.DoorPermissions,
            RequireAll = Base.RequireAllPermissions,
            IsLocked = Base.IsLocked,
            IsOpen = Base.IsOpen,
            Position = transform.TransformPoint(Base.DoorInstallPos),
            Rotation = (transform.rotation * Quaternion.Euler(Base.DoorInstallRot)).eulerAngles,
            Scale = Base.DoorInstallScl,
        };

        GameObject doorGameObject = serializableDoor.SpawnOrUpdateObject(null);
        Door = Door.Get(doorGameObject.GetComponent<DoorVariant>());
        Door.Transform.parent = transform;

        if (Door is BreakableDoor breakableDoor && Base.DoorHealth > 0f)
        {
            breakableDoor.MaxHealth = Base.DoorHealth;
            breakableDoor.Health = Base.DoorHealth;
        }

        PlayerEvents.InteractingDoor += OnInteractingDoor;
        ServerEvents.DoorDamaged += OnDoorDamaged;
        ServerEvents.DoorLockChanged += OnDoorLockChanged;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        ZAMERTPlugin.Singleton?.CustomDoors?.Remove(this);
        PlayerEvents.InteractingDoor -= OnInteractingDoor;
        ServerEvents.DoorDamaged -= OnDoorDamaged;
        ServerEvents.DoorLockChanged -= OnDoorLockChanged;
    }

    public void OnInteractingDoor(PlayerInteractingDoorEventArgs ev)
    {
        if (!ev.IsAllowed || !ev.Door.Equals(Door))
        {
            return;
        }
        Animator.Play(Door.IsOpened ? Base.CloseAnimation : Base.OpenAnimation);
    }

    public void OnDoorDamaged(DoorDamagedEventArgs ev)
    {
        if (Door == null || ev.Door != Door)
        {
            return;
        }
        if (Door is BreakableDoor breakableDoor && breakableDoor.Health <= 0f)
        {
            Animator.Play(Base.BrokenAnimation);
        }
    }

    public void OnDoorLockChanged(DoorLockChangedEventArgs ev)
    {
        if (Door == null || ev.Door != Door)
        {
            return;
        }
        if (ev.LockReason == DoorLockReason.None)
        {
            Animator.Play(Base.UnlockAnimation);
        }
        else
        {
            Animator.Play(Base.LockAnimation);
        }
    }
}
}
