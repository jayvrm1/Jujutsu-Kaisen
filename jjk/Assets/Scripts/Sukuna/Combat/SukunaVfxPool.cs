using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight object pool for frequently spawned Sukuna slash & impact VFX.
/// </summary>
public class SukunaVfxPool : MonoBehaviour
{
    public static SukunaVfxPool Instance { get; private set; }

    private readonly Dictionary<GameObject, Queue<GameObject>> _pools = new Dictionary<GameObject, Queue<GameObject>>();
    private readonly Queue<GameObject> _impactPool = new Queue<GameObject>();
    private Material _slashMaterial;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    public void SetSlashMaterial(Material mat)
    {
        _slashMaterial = mat;
    }

    public GameObject SpawnFromPool(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        if (prefab == null) return null;

        if (!_pools.TryGetValue(prefab, out Queue<GameObject> q))
        {
            q = new Queue<GameObject>();
            _pools[prefab] = q;
        }

        GameObject obj = null;
        while (q.Count > 0 && obj == null)
        {
            obj = q.Dequeue();
        }

        if (obj == null)
        {
            obj = Instantiate(prefab, pos, rot);
        }
        else
        {
            obj.transform.SetPositionAndRotation(pos, rot);
            obj.SetActive(true);
        }

        TrailRenderer tr = obj.GetComponentInChildren<TrailRenderer>();
        if (tr != null) tr.Clear();

        return obj;
    }

    public void ReturnToPool(GameObject prefab, GameObject instance)
    {
        if (instance == null) return;
        if (prefab == null)
        {
            Destroy(instance);
            return;
        }

        if (!_pools.TryGetValue(prefab, out Queue<GameObject> q))
        {
            q = new Queue<GameObject>();
            _pools[prefab] = q;
        }

        instance.SetActive(false);
        q.Enqueue(instance);
    }

    public void SpawnSlashBurst(Vector3 pos, Quaternion rot, float scale = 1f)
    {
        GameObject fx = _impactPool.Count > 0 ? _impactPool.Dequeue() : null;
        if (fx == null)
        {
            fx = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fx.name = "PooledSlashArcFX";
            Collider col = fx.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer rend = fx.GetComponent<Renderer>();
            if (rend != null && _slashMaterial != null) rend.sharedMaterial = _slashMaterial;
        }

        fx.transform.SetPositionAndRotation(pos, rot);
        fx.transform.localScale = new Vector3(1.4f * scale, 0.08f * scale, 0.35f * scale);
        fx.SetActive(true);
        StartCoroutine(RecycleSlashBurst(fx));
    }

    private IEnumerator RecycleSlashBurst(GameObject fx)
    {
        yield return new WaitForSeconds(0.18f);
        if (fx != null)
        {
            fx.SetActive(false);
            _impactPool.Enqueue(fx);
        }
    }
}
