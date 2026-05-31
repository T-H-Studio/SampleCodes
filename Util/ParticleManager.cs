using UnityEngine;
using UnityEngine.Pool;
using System.Collections.Generic;
using ParallelCommon;
using Cysharp.Threading.Tasks;
using UniRx.Triggers;
using UniRx;

public class ParticlePoolManager : Singleton<ParticlePoolManager>
{
    private Transform particleRoot;
    private readonly Dictionary<string, ObjectPool<ParticleSystem>> pools = new();

    private int activeAllParticles;
    private const int MAX_ALL_ACTIVE_PARTICLES = 1000;

    /// <summary>
    /// パーティクルオブジェクトのプールを作成
    /// </summary>
    /// <param name="path">生成したいパーティクルのAddressableAsset上のフルパス</param>
    /// <param name="defaultPoolingCount">最初から生成しておくパーティクルの数</param>
    /// <param name="maxPoolingCount">保持出来る最大パーティクルの数</param>
    /// <returns></returns>
    public async UniTask CreatePool(string path, int defaultPoolingCount, int maxPoolingCount)
    {
        //既に存在するPoolなら再生成しない
        if (pools.TryGetValue(path, out var pool) == true)
        {
            return;
        }

        if (defaultPoolingCount > maxPoolingCount)
        {
            Debug.LogError("defaultPoolingCountはmaxPoolingCount以下に設定してください");
            defaultPoolingCount = maxPoolingCount;
        }

        if (particleRoot == null)
        {
            //空のGameObjectを生成してそれを適用
            particleRoot = new GameObject("PoolParticleRoot").transform;
        }

        await AddressablePrefabCacher.Instance.PreLoadAddressablePrefabAsync(path);
        var prefab = AddressablePrefabCacher.Instance.GetLoadedAddressablePrefab(path);

        pools[path] = new ObjectPool<ParticleSystem>(
            () => CreateInstance(prefab, pools[path]),
            OnGet,
            actionOnRelease: ps => OnRelease(ps, pools[path], maxPoolingCount),
            OnDestroyPoolObject,
            false,
            defaultPoolingCount,
            maxPoolingCount
        );
    }

    /// <summary>
    /// パーティクルを表示
    /// </summary>
    public void Play(string path, Vector3 position, Quaternion? rotation = null)
    {
        if (!pools.TryGetValue(path, out var pool))
        {
            Debug.LogWarning($"Particle Path not found: {path}");
            return;
        }

        if (activeAllParticles >= MAX_ALL_ACTIVE_PARTICLES)
        {
            Debug.LogWarning($"Particleの総最大表示数に到達しました");
            return;
        }

        var ps = pool.Get();
        ps.transform.SetPositionAndRotation(position, rotation ?? ps.transform.rotation);
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.Play(true);
    }

    private ParticleSystem CreateInstance(GameObject prefab, ObjectPool<ParticleSystem> pool)
    {
        var obj = Object.Instantiate(prefab, particleRoot);
        obj.SetActive(false);

        //対象のパーティクルの終わった時の挙動を「Disable(非表示)」にしておいて、OnDisableにReleaseを仕込む
        var ps = obj.GetComponent<ParticleSystem>();
        obj.OnDisableAsObservable()
              .Subscribe(_ => { pool.Release(ps); });
        var main = ps.main;
        main.playOnAwake = false;
        main.stopAction = ParticleSystemStopAction.Disable;

        return ps;
    }

    private void OnGet(ParticleSystem ps)
    {
        activeAllParticles++;
        ps.gameObject.SetActive(true);
    }

    private void OnRelease(ParticleSystem ps, ObjectPool<ParticleSystem> pool, int maxCount)
    {
        if (pool.CountAll > maxCount)
        {
            Debug.LogWarning(@$"生成数({pool.CountAll})がプールの MaxSize ({maxCount}) を超えました: {ps.gameObject.name}。
                                頻繁にこれが出るようならCreatePool時のdefaultPoolingCountとmaxPoolingCountを見直してください。");
        }

        activeAllParticles--;
    }

    private void OnDestroyPoolObject(ParticleSystem ps)
    {
        Object.Destroy(ps.gameObject);
    }
}
