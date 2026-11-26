// DOTween 轻量兼容实现
// 覆盖 HideFindSeek 工程用到的全部 DOTween API，补间动画在编辑器与运行时均真实可用。
// 说明：这是自包含实现，不依赖网络或外部 DLL。
// 若日后安装了官方 DOTween，请删除本文件（Assets/Compatibility 目录），避免类型冲突。
#if !DOTWEEN_OFFICIAL
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DG.Tweening
{
    public enum Ease
    {
        Unset, Linear,
        InQuad, OutQuad, InOutQuad,
        InCubic, OutCubic, InOutCubic,
        InQuart, OutQuart, InOutQuart,
        InQuint, OutQuint, InOutQuint,
        InSine, OutSine, InOutSine,
        InExpo, OutExpo, InOutExpo,
        InCirc, OutCirc, InOutCirc,
        InBack, OutBack, InOutBack,
        InElastic, OutElastic, InOutElastic,
        InBounce, OutBounce, InOutBounce
    }

    public enum LoopType { Restart, Yoyo, Incremental }

    public delegate void TweenCallback();

    public sealed class Tween
    {
        internal object target;
        internal object id;
        internal float duration = 1f;
        internal float elapsed;
        internal float delay;
        internal Ease ease = Ease.Unset;
        internal float easeParam = 1.70158f;
        internal int loops = 1;
        internal LoopType loopType = LoopType.Restart;
        internal TweenCallback callback;
        internal Action<Tween, float> applier;
        internal Action<Tween> restorer;
        internal bool finished;

        public Tween SetEase(Ease value) { ease = value; return this; }
        public Tween SetEase(Ease value, float overshoot) { ease = value; easeParam = overshoot; return this; }
        public Tween SetLoops(int value, LoopType type) { loops = value; loopType = type; return this; }
        public Tween SetDelay(float value) { delay = value; return this; }
        public Tween SetId(object value) { id = value; return this; }
        public Tween OnComplete(TweenCallback cb) { callback = cb; return this; }

        internal void Cancel(bool restore)
        {
            if (restore && !finished && restorer != null) restorer(this);
        }

        // 返回 true 表示补间已结束，可由驱动列表移除
        internal bool Step(float dt)
        {
            if (delay > 0f)
            {
                delay -= dt;
                if (delay > 0f) return false;
                dt = -delay; // 把 delay 用掉的时间计入本帧
                delay = 0f;
            }

            elapsed += dt;
            float denom = duration > 0.00001f ? duration : 0.00001f;
            int cycle = Mathf.FloorToInt(elapsed / denom);
            int total = loops < 0 ? -1 : Mathf.Max(1, loops);

            if (total > 0 && cycle >= total)
            {
                float endP = (loopType == LoopType.Yoyo && (total & 1) == 0) ? 0f : 1f;
                if (applier != null) applier(this, EaseUtil.Value(ease, endP, easeParam));
                if (restorer != null) restorer(this);
                finished = true;
                if (callback != null) callback();
                return true;
            }

            float local = elapsed / denom - cycle;
            float p = Mathf.Clamp01(local);
            if (loopType == LoopType.Yoyo && (cycle & 1) == 1) p = 1f - p;
            if (applier != null) applier(this, EaseUtil.Value(ease, p, easeParam));
            return false;
        }
    }

    internal static class EaseUtil
    {
        internal static float Value(Ease ease, float t, float p)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case Ease.Linear: return t;
                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.InOutQuad: return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
                case Ease.InCubic: return t * t * t;
                case Ease.OutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case Ease.InOutCubic: return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
                case Ease.InQuart: return t * t * t * t;
                case Ease.OutQuart: return 1f - Mathf.Pow(1f - t, 4f);
                case Ease.InOutQuart: return t < 0.5f ? 8f * t * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 4f) / 2f;
                case Ease.InSine: return 1f - Mathf.Cos(t * Mathf.PI * 0.5f);
                case Ease.OutSine: return Mathf.Sin(t * Mathf.PI * 0.5f);
                case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1f) / 2f;
                case Ease.InExpo: return t <= 0f ? 0f : Mathf.Pow(2f, 10f * t - 10f);
                case Ease.OutExpo: return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
                case Ease.InCirc: return 1f - Mathf.Sqrt(1f - t * t);
                case Ease.OutCirc: return Mathf.Sqrt(1f - (t - 1f) * (t - 1f));
                case Ease.InOutCirc:
                    return t < 0.5f
                        ? (1f - Mathf.Sqrt(1f - 4f * t * t)) / 2f
                        : (Mathf.Sqrt(1f - Mathf.Pow(-2f * t + 2f, 2f)) + 1f) / 2f;
                case Ease.InBack:
                {
                    float c1 = p > 0f ? p : 1.70158f;
                    return (c1 + 1f) * t * t * t - c1 * t * t;
                }
                case Ease.OutBack:
                {
                    float c1 = p > 0f ? p : 1.70158f;
                    float u = t - 1f;
                    return 1f + (c1 + 1f) * u * u * u + c1 * u * u;
                }
                case Ease.InOutBack:
                {
                    float c1 = (p > 0f ? p : 1.70158f) * 1.525f;
                    return t < 0.5f
                        ? Mathf.Pow(2f * t, 2f) * ((c1 + 1f) * 2f * t - c1) / 2f
                        : (Mathf.Pow(2f * t - 2f, 2f) * ((c1 + 1f) * (2f * t - 2f) + c1) + 2f) / 2f;
                }
                case Ease.OutBounce: return OutBounce(t);
                case Ease.InBounce: return 1f - OutBounce(1f - t);
                case Ease.InOutBounce:
                    return t < 0.5f ? (1f - OutBounce(1f - 2f * t)) / 2f : (1f + OutBounce(2f * t - 1f)) / 2f;
                default: return t; // Unset / Elastic 等未用到，退化为线性
            }
        }

        private static float OutBounce(float t)
        {
            float n = 7.5625f, d = 2.75f;
            if (t < 1f / d) return n * t * t;
            if (t < 2f / d) { t -= 1.5f / d; return n * t * t + 0.75f; }
            if (t < 2.5f / d) { t -= 2.25f / d; return n * t * t + 0.9375f; }
            t -= 2.625f / d; return n * t * t + 0.984375f;
        }
    }

    public static class DOTween
    {
        internal static readonly List<Tween> Active = new List<Tween>();

        internal static Tween Add(Tween t)
        {
            TweenRunner.Ensure();
            Active.Add(t);
            return t;
        }

        // 按 SetId 设置的 id 杀掉补间
        public static void Kill(object id)
        {
            if (id == null) return;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                if (object.Equals(Active[i].id, id))
                {
                    Active[i].Cancel(true);
                    Active.RemoveAt(i);
                }
            }
        }

        internal static void KillTarget(object target)
        {
            if (target == null) return;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                if (object.Equals(Active[i].target, target))
                {
                    Active[i].Cancel(true);
                    Active.RemoveAt(i);
                }
            }
        }
    }

    internal sealed class TweenRunner : MonoBehaviour
    {
        private static TweenRunner _instance;

        internal static void Ensure()
        {
            if (_instance != null) return;
            GameObject go = new GameObject("[DOTweenCompat]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _instance = go.AddComponent<TweenRunner>();
        }

        private void Update()
        {
            // Step() 会触发 OnComplete 回调，回调里可能 Kill 其他 tween 或新建 tween，
            // 从而修改 DOTween.Active。直接按索引遍历/RemoveAt 会因列表尺寸变化而越界。
            // 这里先做一份快照遍历，结束时再按“引用”逐个移除已完成的 tween。
            Tween[] snapshot = DOTween.Active.ToArray();
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < snapshot.Length; i++)
            {
                Tween t = snapshot[i];
                if (t == null || t.finished) continue;
                // 若该 tween 在回调里已被 Kill 移除，则跳过（ finished/Cancel 处理由 Kill 负责）
                if (!DOTween.Active.Contains(t)) continue;
                t.Step(dt);
            }
            // 统一清理已完成项，按引用移除，不受索引变化影响
            for (int i = DOTween.Active.Count - 1; i >= 0; i--)
            {
                Tween t = DOTween.Active[i];
                if (t == null || t.finished) DOTween.Active.RemoveAt(i);
            }
        }
    }

    public static class ShortcutExtensions
    {
        public static Tween DOScale(this Transform tr, Vector3 end, float duration)
        {
            Vector3 start = tr != null ? tr.localScale : Vector3.one;
            Tween t = new Tween { target = tr, duration = duration };
            t.applier = (tw, p) => { if (tr != null) tr.localScale = Vector3.LerpUnclamped(start, end, p); };
            return DOTween.Add(t);
        }

        public static Tween DOScale(this Transform tr, float end, float duration)
        {
            Vector3 start = tr != null ? tr.localScale : Vector3.one;
            Vector3 targetScale = new Vector3(end, end, end);
            Tween t = new Tween { target = tr, duration = duration };
            t.applier = (tw, p) => { if (tr != null) tr.localScale = Vector3.LerpUnclamped(start, targetScale, p); };
            return DOTween.Add(t);
        }

        public static Tween DOShakeScale(this Transform tr, float duration)
        {
            Vector3 origin = tr != null ? tr.localScale : Vector3.one;
            Tween t = new Tween { target = tr, duration = duration };
            t.applier = (tw, p) =>
            {
                if (tr == null) return;
                float decay = 1f - p;
                float w = Time.unscaledTime * 26f;
                tr.localScale = origin * (1f + Mathf.Sin(w) * 0.16f * decay);
            };
            t.restorer = tw => { if (tr != null) tr.localScale = origin; };
            return DOTween.Add(t);
        }

        public static Tween DOShakePosition(this Camera cam, float duration, Vector3 strength, int vibrato)
        {
            Vector3 origin = cam != null ? cam.transform.localPosition : Vector3.zero;
            Transform tr = cam != null ? cam.transform : null;
            int v = vibrato > 0 ? vibrato : 10;
            Tween t = new Tween { target = cam, duration = duration };
            t.applier = (tw, p) =>
            {
                if (tr == null) return;
                float decay = 1f - p;
                float w = Time.unscaledTime * (6f + v);
                Vector3 off = new Vector3(
                    Mathf.Sin(w * 1.7f) * strength.x,
                    Mathf.Sin(w * 2.3f + 1f) * strength.y,
                    Mathf.Sin(w * 1.3f + 2f) * strength.z) * decay;
                tr.localPosition = origin + off;
            };
            t.restorer = tw => { if (tr != null) tr.localPosition = origin; };
            return DOTween.Add(t);
        }

        public static Tween DOFieldOfView(this Camera cam, float end, float duration)
        {
            float start = cam != null ? cam.fieldOfView : 60f;
            Tween t = new Tween { target = cam, duration = duration };
            t.applier = (tw, p) => { if (cam != null) cam.fieldOfView = Mathf.LerpUnclamped(start, end, p); };
            return DOTween.Add(t);
        }

        public static void DOKill(this Transform tr)
        {
            DOTween.KillTarget(tr);
        }
    }
}
#endif
