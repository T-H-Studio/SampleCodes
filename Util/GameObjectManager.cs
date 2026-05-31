using UnityEngine;
using UnityEngine.Pool;
using System.Collections.Generic;
using ParallelCommon;
using Cysharp.Threading.Tasks;
using UniRx.Triggers;
using UniRx;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

public class GameObjectManager : Singleton<GameObjectManager>
{
    private Transform objRoot;
    private readonly Dictionary<int, ObjectPool<GameObject>> pools = new();
    private readonly Dictionary<int, ObjectPool<GameObject>> pooledObjectIdList = new Dictionary<int, ObjectPool<GameObject>>(MAX_ALL_POOLING_OBJECTS);

    private int allActiveObjects;
    private int allPoolingObjects;

    /// <summary>
    /// このクラスが管理出来る画面上に同時に存在する最大GameObject数
    /// </summary>
    private const int MAX_ALL_ACTIVE_OBJECTS = 10000;

    /// <summary>
    /// このクラスが管理出来る最大GameObject数
    /// </summary>
    private const int MAX_ALL_POOLING_OBJECTS = 30000;

    /// <summary>
    /// ゲームオブジェクトのプールを作成
    /// </summary>
    /// <param name="path">生成したいオブジェクトのAddressableAsset上のフルパス</param>
    /// <param name="defaultPoolingCount">最初から確保しておくオブジェクトの数</param>
    /// <param name="maxPoolingCount">保持出来る最大オブジェクトの数</param>
    /// <returns></returns>
    public async UniTask CreatePool(string path, int defaultPoolingCount, int maxPoolingCount)
    {
        int id = path.GetHashCode();

        //既に存在するPoolなら再生成しない
        if (pools.TryGetValue(id, out var pool) == true)
        {
            return;
        }

        if (defaultPoolingCount > maxPoolingCount)
        {
            Debug.LogError("defaultPoolingCountはmaxPoolingCount以下に設定してください");
            defaultPoolingCount = maxPoolingCount;
        }

        if (objRoot == null)
        {
            //空のGameObjectを生成してそれを適用
            objRoot = new GameObject("PoolGameObjectRoot").transform;
        }

        await AddressablePrefabCacher.Instance.PreLoadAddressablePrefabAsync(path);
        var prefab = AddressablePrefabCacher.Instance.GetLoadedAddressablePrefab(path);

        pools[id] = new ObjectPool<GameObject>(
            () => CreateInstance(prefab, pools[id]),
            OnGet,
            actionOnRelease: ps => OnRelease(ps, pools[id], maxPoolingCount),
            OnDestroyPoolObject,
#if UNITY_EDITOR
            true,//二重リリースされた時エラーを出すかどうか。Debug用なのでちょっと負荷が増える。
#else
            false,
#endif
            defaultPoolingCount,
            maxPoolingCount
        );
    }
    public async UniTask CreatePool(GameObject prefab, int defaultPoolingCount, int maxPoolingCount)
    {
        int id = RuntimeHelpers.GetHashCode(prefab);

        //既に存在するPoolなら再生成しない
        if (pools.TryGetValue(id, out var pool) == true)
        {
            return;
        }

        if (defaultPoolingCount > maxPoolingCount)
        {
            Debug.LogError("defaultPoolingCountはmaxPoolingCount以下に設定してください");
            defaultPoolingCount = maxPoolingCount;
        }

        if (objRoot == null)
        {
            //空のGameObjectを生成してそれを適用
            objRoot = new GameObject("PoolGameObjectRoot").transform;
        }

        pools[id] = new ObjectPool<GameObject>(
            () => CreateInstance(prefab, pools[id]),
            OnGet,
            actionOnRelease: ps => OnRelease(ps, pools[id], maxPoolingCount),
            OnDestroyPoolObject,
#if UNITY_EDITOR
            true,//二重リリースされた時エラーを出すかどうか。Debug用なのでちょっと負荷が増える。
#else
            false,
#endif
            defaultPoolingCount,
            maxPoolingCount
        );

        await Task.CompletedTask;
    }

    /// <summary>
    /// pathのGameObjectをInstantiateして取得。生成済みならpoolから再利用される。
    /// 使い終わったら必ずReleaseGameObject(GameObject obj)を呼ぶこと。
    /// </summary>
    public GameObject PickGameObject(string path, Vector3? position = null, Quaternion? rotation = null)
    {
        int id = path.GetHashCode();

        if (!pools.TryGetValue(id, out var pool))
        {
            Debug.LogWarning($"GameObject Path not found: {path}");
            return null;
        }

        if (allActiveObjects >= MAX_ALL_ACTIVE_OBJECTS)
        {
            Debug.LogWarning($"GameObjectの総最大表示数に到達しました");
            return null;
        }

        var obj = pool.Get();
        obj.transform.SetPositionAndRotation(position ?? obj.transform.position, rotation ?? obj.transform.rotation);
        obj.SetActive(true);

        return obj;
    }
    public GameObject PickGameObject(GameObject prefab, Vector3? position = null, Quaternion? rotation = null)
    {
        int id = RuntimeHelpers.GetHashCode(prefab);

        if (!pools.TryGetValue(id, out var pool))
        {
            Debug.LogWarning($"GameObject not found: {prefab}");
            return null;
        }

        if (allActiveObjects >= MAX_ALL_ACTIVE_OBJECTS)
        {
            Debug.LogWarning($"GameObjectの総最大表示数に到達しました");
            return null;
        }

        var obj = pool.Get();
        obj.transform.SetPositionAndRotation(position ?? obj.transform.position, rotation ?? obj.transform.rotation);
        obj.SetActive(true);

        return obj;
    }

    /// <summary>
    /// GameObjectをpoolに返却。
    /// </summary>
    public void ReleaseGameObject(GameObject obj)
    {
        // 破棄済みオブジェクトはアクセスしない（MissingReferenceException 防止）
        if (obj != null)
        {
            int id = RuntimeHelpers.GetHashCode(obj); // GameObjectの一意IDを取得
            if (!pooledObjectIdList.TryGetValue(id, out var pool))
            {
                Debug.LogWarning($"GameObject not found registed pool: {obj.name}");
                return;
            }

            obj.SetActive(false);
            obj.transform.SetParent(objRoot);
            pool.Release(obj);
        }
        else
        {
            Debug.LogWarning($@"GameObjectが外部から削除されました。
                                scriptか、あるいはDestroyされたGameObjectの子として削除に巻き込まれた可能性があります。");
        }
    }

    private GameObject CreateInstance(GameObject prefab, ObjectPool<GameObject> pool)
    {
        if (allPoolingObjects >= MAX_ALL_POOLING_OBJECTS)
        {
            Debug.LogError(@$"GameObjectの生成数がプールの MaxSize ({MAX_ALL_POOLING_OBJECTS}) を超えました: 
                                GameObjectManager.csのMAX_ALL_POOLING_OBJECTSを見直してください。");
            return null;
        }

        var obj = Object.Instantiate(prefab, objRoot);
        obj.SetActive(false);

        int id = RuntimeHelpers.GetHashCode(obj); // GameObjectの一意IDを取得
        pooledObjectIdList[id] = pool;
        allPoolingObjects++;

        return obj;
    }

    private void OnGet(GameObject obj)
    {
        allActiveObjects++;
        obj.SetActive(true);
    }

    private void OnRelease(GameObject obj, ObjectPool<GameObject> pool, int maxCount)
    {
        if (pool.CountAll > maxCount)
        {
            Debug.LogWarning(@$"表示数({pool.CountAll})がプールの MaxSize ({maxCount}) を超えました: {obj.name}。
                                頻繁にこれが出るようならCreatePool時のdefaultPoolingCountとmaxPoolingCountを見直してください。");
        }

        allActiveObjects--;
    }

    private void OnDestroyPoolObject(GameObject obj)
    {
        int id = RuntimeHelpers.GetHashCode(obj); // GameObjectの一意IDを取得
        pooledObjectIdList.Remove(id);
        allPoolingObjects--;

        if (obj != null)
        {
            Object.Destroy(obj);
        }
    }
}
