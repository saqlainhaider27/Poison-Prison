using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class ScreenFader : MonoBehaviour {
    private static ScreenFader _instance;
    private CanvasGroup _group;
    private Image _image;

    private static ScreenFader Instance {
        get {
            if (_instance == null) {
                var go = new GameObject("ScreenFader");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<ScreenFader>();
                _instance.Build();
            }
            return _instance;
        }
    }

    public static bool Busy { get; private set; }

    private void Build() {
        Tweens.Init();
        Canvas canvas = UIFactory.CreateCanvas("FaderCanvas", 1000);
        canvas.transform.SetParent(transform, false);
        _image = UIFactory.CreatePanel("Fade", canvas.transform, new Color(0.03f, 0.02f, 0.01f, 1f));
        _image.rectTransform.Stretch();
        _image.raycastTarget = true;
        _group = _image.gameObject.AddComponent<CanvasGroup>();
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
    }

    public static void FadeIn(float duration) {
        ScreenFader f = Instance;
        f._group.DOKill();
        f._group.blocksRaycasts = true;
        f._group.DOFade(0f, duration).SetEase(Ease.InOutSine).SetUpdate(true).OnComplete(() => {
            f._group.blocksRaycasts = false;
            Busy = false;
        });
    }

    public static void FadeOut(float duration, Action done) {
        ScreenFader f = Instance;
        if (Busy) return;
        Busy = true;
        f._group.DOKill();
        f._group.blocksRaycasts = true;
        f._group.DOFade(1f, duration).SetEase(Ease.InOutSine).SetUpdate(true).OnComplete(() => {
            DOTween.KillAll(false, f._group);
            done?.Invoke();
        });
    }

    public static void SetBlack() {
        ScreenFader f = Instance;
        f._group.DOKill();
        f._group.alpha = 1f;
        f._group.blocksRaycasts = true;
    }
}
