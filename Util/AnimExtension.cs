using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

public static class AnimExtension
{
    /// <summary>
    /// トリガーを発火してアニメーション1回分が終了するまで待つ拡張メソッド
    /// 途中で別ステートに切り替わっても安全に終了
    /// </summary>
    public static async UniTask SetTriggerAndWaitEnd(this Animator animator, string triggerName, float waitingTimeRatio = 1.0f, CancellationToken ct = default)
    {
        try
        {
            if (animator == null)
            {
                Debug.LogError("Animator が null です");
                return;
            }

            // トリガー発火
            animator.SetTrigger(triggerName);

            await WaitAnim(animator, waitingTimeRatio, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // ctキャンセルは無視
        }
        catch (Exception ex)
        {
            Debug.LogError($"SafeAsyncWaitForCompletion: {ex}");
        }
    }
    public static async UniTask SetBoolAndWaitEnd(this Animator animator, string triggerName, bool boolParam, float waitingTimeRatio = 1.0f, CancellationToken ct = default)
    {
        try
        {
            if (animator == null)
            {
                Debug.LogError("Animator が null です");
                return;
            }

            // トリガー発火
            animator.SetBool(triggerName, boolParam);

            await WaitAnim(animator, waitingTimeRatio, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // ctキャンセルは無視
        }
        catch (Exception ex)
        {
            Debug.LogError($"SafeAsyncWaitForCompletion: {ex}");
        }
    }
    private static async UniTask WaitAnim(Animator animator, float waitingTimeRatio, CancellationToken ct)
    {
        // 再生が始まるまで1フレーム待機
        await UniTask.Yield(ct);

        // 現在のステートを記録
        AnimatorStateInfo startState = animator.GetCurrentAnimatorStateInfo(0);
        int startHash = startState.fullPathHash;

        // normalizedTime >= waitingTimeRatio またはステート切り替わりまで待機
        await UniTask.WaitUntil(() =>
        {
            if (animator == null) return true;

            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

            // ステートが変わった場合も終了
            if (stateInfo.fullPathHash != startHash) return true;

            // 同じステートで再生時間がwaitingTimeRatioを超えていたら終了
            return stateInfo.normalizedTime >= waitingTimeRatio;
        }, cancellationToken: ct, cancelImmediately: true);
    }

    /// <summary>
    /// Free版DoTweenでキャンセルトークン付きで待機する為の関数
    /// </summary>
    /// <param name="tween"></param>
    /// <param name="ct"></param>
    /// <returns></returns>
    public static async UniTask SafeAsyncWaitForCompletion(this Tween tween, CancellationToken ct)
    {
        if (tween == null || tween.IsActive() == false) return;

        // Destroy監視タスク
        var cancelTask = Task.Run(async () =>
        {
            try
            {
                await UniTask.WaitUntil(() => ct.IsCancellationRequested || tween.IsActive() == false);
                if (tween.IsActive() == true)
                {
                    tween.Kill();
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // ctキャンセルは無視
            }
            catch (Exception ex)
            {
                Debug.LogError($"SafeAsyncWaitForCompletion: {ex}");
            }
        });

        // Tween 完了タスク
        var tweenTask = tween.AsyncWaitForCompletion();

        try
        {
            // どちらか先に終わる方で await
            await Task.WhenAny(tweenTask, cancelTask);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // ctキャンセルは無視
        }
        catch (Exception ex)
        {
            Debug.LogError($"SafeAsyncWaitForCompletion: {ex}");
        }
    }
}
