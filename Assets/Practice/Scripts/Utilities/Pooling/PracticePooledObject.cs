using System;
using System.Collections.Generic;
using UnityEngine;

public class PracticePooledObject : HaiMonoBehaviour
{
    [Header("Pool Identity (Read-Only)")]
    [SerializeField]
    private GameObject originPrefab;

    [SerializeField]
    private bool isInPool;

    private PracticeObjectPoolManager ownerPoolManager;
    private IPracticePoolable[] cachedPoolables;//bởi vì có tới 3 script gắn cùng nhau
    private readonly Dictionary<Type, Component> cachedComponents = new Dictionary<Type, Component>(4);

    public GameObject OriginPrefab => originPrefab;
    public bool IsInPool => isInPool;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        CachePoolableComponents();
    }

    public T GetCachedComponent<T>() where T : Component
    {
        Type targetType = typeof(T);
        if (cachedComponents.TryGetValue(targetType, out Component cached) && cached != null)
        {
            return (T)cached;
        }

        T resolved = GetComponent<T>();
        if (resolved != null)
        {
            cachedComponents[targetType] = resolved;
        }

        return resolved;
    }

    private void CachePoolableComponents()
    {
        if (cachedPoolables != null && cachedPoolables.Length > 0)
        {
            return;
        }

        cachedPoolables = GetComponentsInChildren<IPracticePoolable>(true);
    }

    public void SetupPoolIdentity(
        GameObject prefabReference,
        PracticeObjectPoolManager poolManager
    )
    {
        originPrefab = prefabReference;
        ownerPoolManager = poolManager;
        CachePoolableComponents();
    }

    public void NotifyTakenFromPool()
    {
        isInPool = false;
        CachePoolableComponents();

        for (int i = 0; i < cachedPoolables.Length; i++)
        {
            if (cachedPoolables[i] != null)
            {
                cachedPoolables[i].ResetRuntimeState();
                cachedPoolables[i].OnTakenFromPool();
            }
        }
    }

    public void NotifyReturnedToPool()
    {
        isInPool = true;
        CachePoolableComponents();

        for (int i = 0; i < cachedPoolables.Length; i++)
        {
            if (cachedPoolables[i] != null)
            {
                // Chỉ gọi OnReturnedToPool() khi thu hồi (tránh ResetRuntimeState() bật lại collider ngay trước SetActive(false)).
                cachedPoolables[i].OnReturnedToPool();
            }
        }
    }
}