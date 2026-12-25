using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public static class Tweens {
    private static bool _ready;

    public static void Init() {
        if (_ready) return;
        _ready = true;
        DOTween.Init(false, true, LogBehaviour.ErrorsOnly).SetCapacity(400, 80);
        DOTween.defaultTimeScaleIndependent = true;
        DOTween.defaultAutoKill = true;
    }

    public static CanvasGroup Group(Component c) {
        CanvasGroup g = c.GetComponent<CanvasGroup>();
        return g != null ? g : c.gameObject.AddComponent<CanvasGroup>();
    }

    public static Sequence ShowScreen(RectTransform screen, RectTransform window, float delay = 0f) {
        Init();
        screen.gameObject.SetActive(true);
        CanvasGroup g = Group(screen);
        screen.DOKill(true);
        g.DOKill();
        g.alpha = 0f;
        g.interactable = true;
        g.blocksRaycasts = true;
        Sequence s = DOTween.Sequence().SetUpdate(true).SetTarget(screen).SetDelay(delay);
        s.Append(g.DOFade(1f, 0.22f).SetEase(Ease.OutQuad));
        if (window != null) {
            window.DOKill(true);
            window.localScale = Vector3.one * 0.86f;
            s.Join(window.DOScale(1f, 0.42f).SetEase(Ease.OutBack, 1.6f));
        }
        return s;
    }

    public static Sequence HideScreen(RectTransform screen, RectTransform window, Action done = null) {
        Init();
        CanvasGroup g = Group(screen);
        screen.DOKill(true);
        g.DOKill();
        g.interactable = false;
        g.blocksRaycasts = false;
        Sequence s = DOTween.Sequence().SetUpdate(true).SetTarget(screen);
        s.Append(g.DOFade(0f, 0.18f).SetEase(Ease.InQuad));
        if (window != null) {
            window.DOKill(true);
            s.Join(window.DOScale(0.92f, 0.18f).SetEase(Ease.InQuad));
        }
        s.OnComplete(() => {
            screen.gameObject.SetActive(false);
            if (window != null) window.localScale = Vector3.one;
            done?.Invoke();
        });
        return s;
    }

    public static void Stagger(RectTransform parent, float delay, float step, Vector2 offset) {
        Init();
        int i = 0;
        foreach (RectTransform child in parent) {
            if (!child.gameObject.activeSelf) continue;
            CanvasGroup g = Group(child);
            child.DOKill(true);
            g.DOKill();
            Vector2 target = child.anchoredPosition;
            child.anchoredPosition = target + offset;
            g.alpha = 0f;
            float d = delay + step * i++;
            child.DOAnchorPos(target, 0.5f).SetDelay(d).SetEase(Ease.OutBack, 1.2f).SetUpdate(true);
            g.DOFade(1f, 0.3f).SetDelay(d).SetUpdate(true);
        }
    }

    public static void Punch(Transform t, float amount = 0.15f, float duration = 0.3f) {
        Init();
        t.DOKill(true);
        t.localScale = Vector3.one;
        t.DOPunchScale(Vector3.one * amount, duration, 6, 0.6f).SetUpdate(true);
    }
}
