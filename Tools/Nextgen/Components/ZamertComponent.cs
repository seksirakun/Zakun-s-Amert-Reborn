using System;
using System.Collections.Generic;
using UnityEngine;
using ZamertNext.Studio;

namespace ZamertNext
{
    public abstract class ZamertComponent : MonoBehaviour
    {
        private const string Local = "@scene";

        [SerializeField, HideInInspector] private string json = string.Empty;
        [SerializeField, HideInInspector] private List<GameObject> references = new List<GameObject>();

        [NonSerialized] private object _data;
        [NonSerialized] private string _loaded;
        [NonSerialized] private bool _broken;

        public abstract Type DataType { get; }

        public virtual string OwnerKind => null;

        public object Definition
        {
            get
            {
                if (_data == null || _loaded != json)
                    Load();
                return _data;
            }
        }

        public string Json => json;

        public bool IsBroken
        {
            get
            {
                _ = Definition;
                return _broken;
            }
        }

        private void Load()
        {
            _loaded = json;
            _broken = false;
            _data = null;
            try
            {
                _data = string.IsNullOrEmpty(json) ? null : ZJson.Read(json, DataType);
            }
            catch (Exception error)
            {
                _broken = true;
                Debug.LogError("ZAMERT: the data of '" + name + "' cannot be read and was left untouched: " + error.Message, this);
            }

            if (_data == null)
            {
                _data = Activator.CreateInstance(DataType);
                Created(_data);
            }
        }

        protected virtual void Created(object definition)
        {
        }

        public void Save()
        {
            if (_data == null)
                Load();
            if (_broken)
            {
                Debug.LogWarning("ZAMERT: '" + name + "' was not saved, because its stored data cannot be read. Reset it in the inspector first.", this);
                return;
            }

            List<GameObject> used = new List<GameObject>();
            ZReferences.Replace(_data, reference =>
            {
                if (reference == null || reference.Schematic != Local || reference.Id < 0 || reference.Id >= references.Count)
                    return reference;
                GameObject target = references[reference.Id];
                int index = used.FindIndex(x => Same(x, target));
                if (index < 0)
                {
                    index = used.Count;
                    used.Add(target);
                }

                return new ZObjectRef { Schematic = Local, Id = index };
            });
            references = used;
            json = ZJson.Write(_data, false);
            _loaded = json;
        }

        private static bool Same(GameObject a, GameObject b)
        {
            if (ReferenceEquals(a, b))
                return true;
            return !ReferenceEquals(a, null) && !ReferenceEquals(b, null) && a.GetInstanceID() == b.GetInstanceID();
        }

        public void Replace(object definition)
        {
            if (definition == null || !DataType.IsInstanceOfType(definition))
                throw new ArgumentException("Wrong kind of definition.", nameof(definition));
            _ = Definition;
            if (_broken)
                return;
            _data = definition;
            Save();
        }

        public void StartOver()
        {
            _data = Activator.CreateInstance(DataType);
            Created(_data);
            _broken = false;
            references = new List<GameObject>();
            json = ZJson.Write(_data, false);
            _loaded = json;
        }

        public GameObject Resolve(ZObjectRef reference)
        {
            if (reference == null || reference.Schematic != Local || reference.Id < 0 || reference.Id >= references.Count)
                return null;
            return references[reference.Id];
        }

        public static ZObjectRef Lost => new ZObjectRef { Schematic = Local, Id = -1 };

        public static bool IsLocal(ZObjectRef reference) => reference != null && reference.Schematic == Local;

        public ZObjectRef Adopt(ZamertComponent from, ZObjectRef reference)
        {
            if (reference == null || reference.Schematic != Local || from == null || from == this)
                return reference;
            if (reference.Id < 0 || reference.Id >= from.references.Count)
                return Lost;
            GameObject target = from.references[reference.Id];
            int index = references.FindIndex(x => Same(x, target));
            if (index < 0)
            {
                index = references.Count;
                references.Add(target);
            }

            return new ZObjectRef { Schematic = Local, Id = index };
        }

        public ZObjectRef Reference(GameObject target)
        {
            if (target == null)
                return null;
            int index = references.IndexOf(target);
            if (index < 0)
            {
                index = references.Count;
                references.Add(target);
            }

            return new ZObjectRef { Schematic = Local, Id = index };
        }
    }
}
