using UnityEngine;

/// <summary>
/// Controls the cute fishing character's animations and expressions.
/// </summary>
public class FishingCharacter : MonoBehaviour
{
    public Transform HeadTransform;
    public Transform RightArm;
    public Transform HandTransform;
    public Transform LeftEye;
    public Transform RightEye;
    public Transform MouthTransform;

    Vector3 baseLocalPosition;
    float idleTimer;
    float blinkTimer;
    float blinkInterval = 3f;
    bool isBlinking;
    float blinkDuration = 0.15f;
    float blinkTime;

    CharacterState currentState = CharacterState.Idle;
    float stateTimer;

    // Cached original scales
    Vector3 leftEyeOrigScale;
    Vector3 rightEyeOrigScale;
    Vector3 mouthOrigScale;

    public enum CharacterState
    {
        Idle,
        Casting,
        Waiting,
        Excited,
        Reeling,
        Celebrating,
        Disappointed
    }

    void Start()
    {
        baseLocalPosition = transform.localPosition;
        blinkTimer = Random.Range(2f, 4f);

        if (LeftEye != null) leftEyeOrigScale = LeftEye.localScale;
        if (RightEye != null) rightEyeOrigScale = RightEye.localScale;
        if (MouthTransform != null) mouthOrigScale = MouthTransform.localScale;
    }

    /// <summary>
    /// Override the base position (used when spawning at a network-assigned position).
    /// </summary>
    public void SetBasePosition(Vector3 pos)
    {
        baseLocalPosition = pos;
        transform.localPosition = pos;
    }

    void Update()
    {
        idleTimer += Time.deltaTime;
        UpdateBlink();
        UpdateAnimation();
    }

    void UpdateBlink()
    {
        if (currentState == CharacterState.Celebrating) return;

        blinkTimer -= Time.deltaTime;
        if (blinkTimer <= 0 && !isBlinking)
        {
            isBlinking = true;
            blinkTime = 0;
            SetEyeScale(new Vector3(1, 0.1f, 1));
        }

        if (isBlinking)
        {
            blinkTime += Time.deltaTime;
            if (blinkTime > blinkDuration)
            {
                isBlinking = false;
                SetEyeScale(Vector3.one);
                blinkTimer = Random.Range(2f, 5f);
            }
        }
    }

    void SetEyeScale(Vector3 scale)
    {
        if (LeftEye != null)
            LeftEye.localScale = new Vector3(leftEyeOrigScale.x * scale.x, leftEyeOrigScale.y * scale.y, 1);
        if (RightEye != null)
            RightEye.localScale = new Vector3(rightEyeOrigScale.x * scale.x, rightEyeOrigScale.y * scale.y, 1);
    }

    void UpdateAnimation()
    {
        stateTimer += Time.deltaTime;

        switch (currentState)
        {
            case CharacterState.Idle:
                AnimateIdle();
                break;
            case CharacterState.Casting:
                AnimateCasting();
                break;
            case CharacterState.Waiting:
                AnimateWaiting();
                break;
            case CharacterState.Excited:
                AnimateExcited();
                break;
            case CharacterState.Reeling:
                AnimateReeling();
                break;
            case CharacterState.Celebrating:
                AnimateCelebrating();
                break;
            case CharacterState.Disappointed:
                AnimateDisappointed();
                break;
        }
    }

    void AnimateIdle()
    {
        // Gentle bobbing
        float bob = Mathf.Sin(idleTimer * 1.5f) * 0.02f;
        transform.localPosition = baseLocalPosition + new Vector3(0, bob, 0);

        // Head slight tilt
        if (HeadTransform != null)
            HeadTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(idleTimer * 0.8f) * 2f);

        // Arm resting position
        if (RightArm != null)
            RightArm.localRotation = Quaternion.Euler(0, 0, -30 + Mathf.Sin(idleTimer) * 2f);
    }

    void AnimateCasting()
    {
        // Arm swings forward
        if (RightArm != null)
        {
            float t = Mathf.Clamp01(stateTimer / 0.4f);
            float angle = Mathf.Lerp(-30, -80, t);
            RightArm.localRotation = Quaternion.Euler(0, 0, angle);
        }

        // Body leans forward
        float lean = Mathf.Sin(Mathf.Clamp01(stateTimer / 0.4f) * Mathf.PI) * 5f;
        transform.rotation = Quaternion.Euler(0, 0, -lean);

        if (stateTimer > 0.5f)
            SetState(CharacterState.Waiting);
    }

    void AnimateWaiting()
    {
        // Patient waiting - gentle movement
        float bob = Mathf.Sin(idleTimer * 1f) * 0.015f;
        transform.localPosition = baseLocalPosition + new Vector3(0, bob, 0);

        // Head looking at water
        if (HeadTransform != null)
            HeadTransform.localRotation = Quaternion.Euler(0, 0, 5 + Mathf.Sin(idleTimer * 0.5f) * 2f);

        // Arm holding rod steady
        if (RightArm != null)
            RightArm.localRotation = Quaternion.Euler(0, 0, -50 + Mathf.Sin(idleTimer * 0.8f) * 1f);
    }

    void AnimateExcited()
    {
        // Bouncing excitedly
        float bounce = Mathf.Abs(Mathf.Sin(stateTimer * 8f)) * 0.08f;
        transform.localPosition = baseLocalPosition + new Vector3(0, bounce, 0);

        // Head perks up
        if (HeadTransform != null)
            HeadTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(stateTimer * 10f) * 5f);

        // Widen mouth
        if (MouthTransform != null)
            MouthTransform.localScale = new Vector3(mouthOrigScale.x * 1.5f, mouthOrigScale.y * 1.5f, 1);

        // Eyes wide
        SetEyeScale(new Vector3(1.2f, 1.2f, 1));
    }

    void AnimateReeling()
    {
        // Pulling motion
        float pull = Mathf.Sin(stateTimer * 6f) * 0.04f;
        transform.localPosition = baseLocalPosition + new Vector3(pull, 0.02f, 0);

        // Arm pulling back
        if (RightArm != null)
        {
            float angle = -50 + Mathf.Sin(stateTimer * 6f) * 15f;
            RightArm.localRotation = Quaternion.Euler(0, 0, angle);
        }

        // Body leaning back
        transform.rotation = Quaternion.Euler(0, 0, 5 + Mathf.Sin(stateTimer * 4f) * 3f);
    }

    void AnimateCelebrating()
    {
        // Happy jumping
        float jump = Mathf.Abs(Mathf.Sin(stateTimer * 4f)) * 0.15f;
        transform.localPosition = baseLocalPosition + new Vector3(0, jump, 0);

        // Happy eyes (^ ^)
        SetEyeScale(new Vector3(1, 0.3f, 1));

        // Big smile
        if (MouthTransform != null)
            MouthTransform.localScale = new Vector3(mouthOrigScale.x * 2f, mouthOrigScale.y * 1.5f, 1);

        // Arms up
        if (RightArm != null)
            RightArm.localRotation = Quaternion.Euler(0, 0, -120 + Mathf.Sin(stateTimer * 5f) * 10f);

        if (stateTimer > 2f)
            SetState(CharacterState.Idle);
    }

    void AnimateDisappointed()
    {
        // Slump down
        float droop = -0.03f;
        transform.localPosition = baseLocalPosition + new Vector3(0, droop, 0);

        // Head down
        if (HeadTransform != null)
            HeadTransform.localRotation = Quaternion.Euler(0, 0, 10);

        // Small mouth
        if (MouthTransform != null)
            MouthTransform.localScale = new Vector3(mouthOrigScale.x * 0.5f, mouthOrigScale.y * 0.5f, 1);

        if (stateTimer > 1.5f)
            SetState(CharacterState.Idle);
    }

    public void SetState(CharacterState newState)
    {
        currentState = newState;
        stateTimer = 0;

        // Reset visual state
        transform.rotation = Quaternion.identity;
        if (MouthTransform != null)
            MouthTransform.localScale = mouthOrigScale;
        if (!isBlinking)
            SetEyeScale(Vector3.one);
    }

    public CharacterState GetState() => currentState;
}
