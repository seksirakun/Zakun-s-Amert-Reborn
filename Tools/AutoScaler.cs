namespace ZAMERT
{
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class AutoScaler : MonoBehaviour
{
    private void OnDrawGizmos()
    {
        if (!Activate) return;
        Activate = false;
        pairs.Clear();
        foreach (Transform game in this.transform.GetComponentsInChildren<Transform>())
        {
            Vector3 v1 = game.position;
            Vector3 v2 = game.eulerAngles;
            Vector3 v3 = game.lossyScale;
            pairs.Add(game, new Values(IsEmpty(game.gameObject) && ResetPos ? Vector3.zero : new Vector3(v1.x, v1.y, v1.z),
                IsEmpty(game.gameObject) && ResetRot ? Vector3.zero : new Vector3(v2.x, v2.y, v2.z), 
                IsEmpty(game.gameObject) && ResetScl ? Vector3.one : new Vector3(v3.x, v3.y, v3.z)));
        }
        List<Transform> list = new List<Transform> { };
        list.AddRange(this.transform.GetComponentsInChildren<Transform>());
        list.ForEach(x =>
        {
            Values values = pairs[x];
            x.position = values.pos;
            x.eulerAngles = values.rot;
            Vector3 parentScale = x.parent == null ? Vector3.one : x.parent.lossyScale;
            x.localScale = new Vector3(
                parentScale.x == 0f ? values.scl.x : values.scl.x / parentScale.x,
                parentScale.y == 0f ? values.scl.y : values.scl.y / parentScale.y,
                parentScale.z == 0f ? values.scl.z : values.scl.z / parentScale.z);

        });

    }

    bool IsEmpty(GameObject game)
    {
        if (game == gameObject || game.GetComponents<Component>().Length == 1)
            return true;
        if (!game.TryGetComponent<MeshFilter>(out _) && !game.TryGetComponent<Light>(out _) && !game.TryGetComponent<PickupComponent>(out _))
            return true;
        return false;
    }

    private Vector3 operatorDivide(Vector3 vector, Vector3 vector1)
    {
        return new Vector3(vector.x / vector1.x, vector.y / vector1.y, vector.z / vector1.z);
    }

    public bool Activate;
    public bool ResetPos;
    public bool ResetRot;
    public bool ResetScl = true;

    public struct Values
    {
        public Values(Vector3 v1, Vector3 v2, Vector3 v3)
        {
            pos = v1;
            rot = v2;
            scl = v3;
        }

        public Vector3 pos;
        public Vector3 rot;
        public Vector3 scl;
    }

    Dictionary<Transform, Values> pairs = new Dictionary<Transform, Values> { };
}
}
