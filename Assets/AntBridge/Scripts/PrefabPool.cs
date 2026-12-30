using System.Collections.Generic;
using PrimeTween;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Reuses objects instead of creating and destroying them, so restarting a level is instant.</summary>
    public class PrefabPool
    {
        private readonly Transform parent;
        private readonly Dictionary<GameObject, Stack<GameObject>> free = new();
        private readonly Dictionary<GameObject, GameObject> used = new(); // object -> its prefab

        public PrefabPool(Transform parent) => this.parent = parent;

        public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            GameObject item = free.TryGetValue(prefab, out Stack<GameObject> stack) && stack.Count > 0
                ? stack.Pop()
                : Object.Instantiate(prefab, parent);
            item.transform.SetPositionAndRotation(position, rotation);
            item.transform.localScale = prefab.transform.localScale;
            item.SetActive(true);
            used.Add(item, prefab);
            return item;
        }

        public void Release(GameObject item)
        {
            if (!used.Remove(item, out GameObject prefab)) return;
            Store(item, prefab);
        }

        public void ReleaseAll()
        {
            foreach (KeyValuePair<GameObject, GameObject> pair in used) Store(pair.Key, pair.Value);
            used.Clear();
        }

        private void Store(GameObject item, GameObject prefab)
        {
            Tween.StopAll(onTarget: item.transform);
            item.transform.SetParent(parent, false);
            item.SetActive(false);
            if (!free.TryGetValue(prefab, out Stack<GameObject> stack)) free.Add(prefab, stack = new Stack<GameObject>());
            stack.Push(item);
        }
    }
}
