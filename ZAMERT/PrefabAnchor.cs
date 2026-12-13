using Mirror;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZAMERT
{
    public class PrefabAnchor : ZAMERTInteractable
    {
        public new PFADTO Base { get; set; }

        public GameObject SpawnedInstance { get; private set; }

        private bool _anchorDestroyedAfterSpawn;

        protected void Start()
        {
            Base = base.Base as PFADTO;

            if (!ZAMERTPlugin.Singleton.PrefabAnchors.Contains(this))
                ZAMERTPlugin.Singleton.PrefabAnchors.Add(this);

            if (Base.SpawnOnStart)
                SpawnPrefabNow();

            LuaScriptService.ExecuteEvent(this, LuaEventType.Spawned.ToString().ToLowerInvariant(), new LuaExecutionContext
            {
                Detail = Base.PrefabName,
            });
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            ZAMERTPlugin.Singleton?.PrefabAnchors?.Remove(this);

            if (!_anchorDestroyedAfterSpawn && SpawnedInstance != null)
            {
                try
                {
                    NetworkServer.Destroy(SpawnedInstance);
                }
                catch (Exception)
                {
                }
            }
        }

        public GameObject SpawnPrefabNow()
        {
            if (!Active || Base == null || string.IsNullOrWhiteSpace(Base.PrefabName))
                return null;

            SpawnedInstance = ZamertPrefabRegistry.SpawnPrefab(Base.PrefabName, transform.position, transform.rotation, Base.MatchScale ? transform.localScale : Vector3.one);

            if (SpawnedInstance == null)
            {
                ZAMERTLogger.Warn("PrefabAnchor failed to spawn prefab: " + Base.PrefabName);
                return null;
            }

            if (Base.DisableAnchorRenderers)
            {
                foreach (AdminToys.PrimitiveObjectToy toy in GetComponentsInChildren<AdminToys.PrimitiveObjectToy>())
                    toy.NetworkPrimitiveFlags &= ~AdminToys.PrimitiveFlags.Visible;
            }

            if (Base.SpawnAsChild)
                SpawnedInstance.transform.SetParent(transform, true);

            if (Base.DestroyAnchorAfterSpawn)
            {
                _anchorDestroyedAfterSpawn = true;
                Destroy(gameObject, 0.1f);
            }

            return SpawnedInstance;
        }
    }
}
