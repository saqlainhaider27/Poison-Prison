using UnityEngine;

public class VillagerAnimator : MonoBehaviour {
    private static readonly int SPEED = Animator.StringToHash("Speed");
    private static readonly int MOVEMENT = Animator.StringToHash("Movement Tree");
    private const float GESTURE_MAX_SPEED = 0.6f;

    private Animator _anim;
    private Villager _villager;
    private int _movement = MOVEMENT;
    private int _gesture;
    private float _gestureUntil;
    private float _gestureStarted;

    private void Awake() {
        _anim = GetComponent<Animator>();
        _anim.applyRootMotion = false;
        _villager = GetComponentInParent<Villager>();
    }

    private void Start() {
        // Stops a crowd from breathing and stepping in unison.
        if (_gesture == 0) _anim.Play(_movement, 0, Random.value);
    }

    private void Update() {
        // Follows the real speed, so the feet match the ground when an NPC accelerates, brakes or is blocked.
        float speed = _villager.Velocity.magnitude;
        _anim.SetFloat(SPEED, speed, 0.1f, Time.deltaTime);
        if (_gesture == 0) return;

        AnimatorStateInfo info = _anim.GetCurrentAnimatorStateInfo(0);
        bool clipEnded = info.shortNameHash == _gesture && !info.loop && info.normalizedTime > 0.92f;
        bool walkedOff = speed > GESTURE_MAX_SPEED && Time.time - _gestureStarted > 0.3f;
        if (Time.time >= _gestureUntil || clipEnded || walkedOff) StopGesture();
    }

    public void Gesture(string state, float duration) {
        int hash = Animator.StringToHash(state);
        if (_anim == null || !_anim.HasState(0, hash)) return;
        _gesture = hash;
        _gestureStarted = Time.time;
        _gestureUntil = Time.time + duration;
        _anim.CrossFadeInFixedTime(hash, 0.2f, 0, 0f);
    }

    public void StopGesture() {
        if (_gesture == 0) return;
        _gesture = 0;
        _anim.CrossFadeInFixedTime(_movement, 0.2f, 0);
    }

    // Changes how it walks when not gesturing, such as creeping low.
    public void SetMovement(string state) {
        int hash = Animator.StringToHash(state);
        if (_anim == null || hash == _movement || !_anim.HasState(0, hash)) return;
        _movement = hash;
        if (_gesture == 0) _anim.CrossFadeInFixedTime(_movement, 0.2f, 0);
    }
}
