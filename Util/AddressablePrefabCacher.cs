using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using ParallelCommon;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// AddressablePrefabを事前ロード・キャッシュするクラス
/// </summary>
public class AddressablePrefabCacher : Singleton<AddressablePrefabCacher>
{
    private readonly Dictionary<string, GameObject> _cachedPrefabs = new();
    private readonly Dictionary<string, AsyncOperationHandle<GameObject>> _handles = new();


    /// <summary>
    /// 指定したアドレスのPrefabをキャッシュに保存
    /// </summary>
    /// <param name="address"></param>
    /// <returns></returns>
    public async UniTask PreLoadAddressablePrefabAsync(string address)
    {
        if (_cachedPrefabs.ContainsKey(address))
        {
            return;
        }

        var handle = Addressables.LoadAssetAsync<GameObject>(address);
        _handles[address] = handle;
        var prefab = await handle.Task;

        _cachedPrefabs[address] = prefab;
    }

    /// <summary>
    /// 指定したアドレスのPrefabを取得
    /// PreLoad推奨。PreLoadしていない場合は同期的にロードするため、パフォーマンスに影響が出る可能性がある。
    /// </summary>
    public GameObject GetLoadedAddressablePrefab(string address)
    {
        if (_cachedPrefabs.TryGetValue(address, out var prefab))
        {
            return prefab;
        }
        else
        {
            Debug.LogWarning($"Prefab with address '{address}' is not cached. Loading synchronously. but now cached.");
            var handle = Addressables.LoadAssetAsync<GameObject>(address);
            handle.WaitForCompletion();
            prefab = handle.Result;
            _handles[address] = handle;
            _cachedPrefabs[address] = prefab;
            return prefab;
        }
    }

    /// <summary>
    /// キャッシュ内の全Prefabを解放
    /// </summary>
    public void ClearCache()
    {
        foreach (var handle in _handles.Values)
        {
            Addressables.Release(handle);
        }
        _handles.Clear();
        _cachedPrefabs.Clear();
    }
}
