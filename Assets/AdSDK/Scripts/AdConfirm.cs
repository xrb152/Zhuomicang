using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 激励广告确认弹窗。
///
/// 流程：调用方 Show(发奖回调) → 弹出「添加金币 / 看广告获得奖励 / 确认」界面
///       → 玩家点「确认」→ 播放激励视频 → 完整看完才回调，中途关闭或失败都不发奖。
///
/// 编辑器下不播广告，直接回调，方便跑通「点按钮 → 弹窗 → 到账」的整条链路。
/// </summary>
public class AdConfirm : MonoBehaviour
{
    private static AdConfirm instance;

    [SerializeField] private Button btnClose;
    [SerializeField] private Button btnConfirm;
    /// <summary>弹窗里显示的金币数量。预制体没绑也能用：Awake 会按名字「value」自动找。</summary>
    [SerializeField] private Text valueText;

    private Action onCompleted;
    private Action onClosed;

    /// <summary>广告播放中，防止连点确认弹出多段广告。</summary>
    private bool _isPlaying;

    /// <summary>
    /// 弹出确认框。
    /// </summary>
    /// <param name="callBack">广告完整看完后的回调（在这里发奖励）</param>
    /// <param name="reward">弹窗上显示的金币数量，0 表示不改预制体上的旧数值</param>
    /// <param name="onClosed">玩家点了关闭 / 中途放弃时回调，用于恢复调用方按钮状态</param>
    public static void Show(Action callBack, int reward = 0, Action onClosed = null)
    {
        var ins = EnsureInstance();
        if (ins == null)
            return;

        ins.onCompleted = callBack;
        ins.onClosed = onClosed;
        ins._isPlaying = false;
        ins.SetReward(reward);
        ins.SetConfirmInteractable(true);

        ins.gameObject.SetActive(true);
        // 压到同级最后，保证弹在其它 UI 上面
        ins.transform.SetAsLastSibling();
    }

    private static AdConfirm EnsureInstance()
    {
        // Unity 的 == 会识别「已销毁」，场景切换后这里能自动重建
        if (instance != null)
            return instance;

        GameObject prefab = Resources.Load<GameObject>("AdConfirm");
        if (prefab == null)
        {
            Debug.LogError("[广告] AdConfirm 预制体未找到，请确保其位于 Resources 文件夹中。");
            return null;
        }

        var go = Instantiate(prefab);
        instance = go.GetComponent<AdConfirm>();
        if (instance == null)
        {
            Debug.LogError("[广告] AdConfirm 脚本未附加到预制体上，请检查预制体设置。");
            Destroy(go);
            return null;
        }

        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        // 独立 Canvas：默认 sortOrder 是 0，会被游戏内 HUD 盖住，这里抬到最上层
        var canvas = GetComponent<Canvas>();
        if (canvas != null && canvas.sortingOrder < 1000)
            canvas.sortingOrder = 1000;

        if (valueText == null)
        {
            foreach (var text in GetComponentsInChildren<Text>(true))
            {
                if (text.name == "value")
                {
                    valueText = text;
                    break;
                }
            }
        }

        btnClose?.onClick.AddListener(OnClose);
        btnConfirm?.onClick.AddListener(OnConfirm);

        gameObject.SetActive(false);
    }

    private void SetReward(int reward)
    {
        if (reward > 0 && valueText != null)
            valueText.text = reward.ToString();
    }

    private void SetConfirmInteractable(bool interactable)
    {
        if (btnConfirm != null)
            btnConfirm.interactable = interactable;
    }

    private void OnClose()
    {
        _isPlaying = false;
        SetConfirmInteractable(true);
        gameObject.SetActive(false);

        var closed = onClosed;
        onCompleted = null;
        onClosed = null;
        closed?.Invoke();
    }

    private void OnConfirm()
    {
        if (_isPlaying)
            return;

        Debug.Log("[广告] 弹窗确认，开始播放激励视频");

#if UNITY_EDITOR
        // 编辑器下不播真广告，直接当作看完
        Complete();
#else
        if (AdManager.Instance == null)
        {
            Debug.LogError("[广告] 场景里没有 AdManager，无法播放广告");
            OnAdError("广告服务未初始化");
            return;
        }

        _isPlaying = true;
        SetConfirmInteractable(false);
        AdManager.Instance.ShowRewardedVideoAd(OnAdWatched, OnAdError);
#endif
    }

    private void OnAdWatched()
    {
        Debug.Log("[广告] 激励视频观看完成，发放奖励");
        Complete();
    }

    private void Complete()
    {
        _isPlaying = false;
        SetConfirmInteractable(true);

        var completed = onCompleted;
        onCompleted = null;
        onClosed = null;

        gameObject.SetActive(false);
        completed?.Invoke();
    }

    private void OnAdError(string errorMessage)
    {
        _isPlaying = false;
        SetConfirmInteractable(true);

        Debug.LogError($"[广告] 激励视频失败，不发奖励：{errorMessage}");

        GameObject adErrorPrefab = Resources.Load<GameObject>("AdError");
        if (adErrorPrefab != null)
        {
            GameObject adErrorInstance = Instantiate(adErrorPrefab);
            var errorCanvas = adErrorInstance.GetComponent<Canvas>();
            if (errorCanvas != null)
                errorCanvas.sortingOrder = 1100;
            Destroy(adErrorInstance, 1.5f);
        }
        else
        {
            Debug.LogError("AdError 预制体未找到，请确保其位于 Resources 文件夹中。");
        }
    }
}
