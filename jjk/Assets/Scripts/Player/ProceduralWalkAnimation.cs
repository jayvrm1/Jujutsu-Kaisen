using UnityEngine;

/// <summary>
/// Procedural walk/run animation for the primitive humanoid.
/// Swings arms and legs based on CharacterController velocity.
/// No Animator needed — pure procedural.
/// </summary>
public class ProceduralWalkAnimation : MonoBehaviour
{
    [Header("Animation Settings")]
    public float swingAmplitude = 25f;
    public float swingSpeed = 8f;
    public float runSwingMultiplier = 1.5f;
    public float bodyBobAmount = 0.04f;
    public float bodyBobSpeed = 16f;
    public float leanAmount = 5f;

    private CharacterController _cc;
    private Transform _body;

    // Limb references
    private Transform _leftUpperArm, _rightUpperArm;
    private Transform _leftUpperLeg, _rightUpperLeg;
    private Transform _leftLowerArm, _rightLowerArm;
    private Transform _leftLowerLeg, _rightLowerLeg;

    // Original positions
    private Vector3 _bodyOriginalPos;
    private float _timer;

    void Start()
    {
        _cc = GetComponent<CharacterController>();
        _body = transform.Find("Body");

        if (_body == null) return;

        _bodyOriginalPos = _body.localPosition;

        // Find limbs
        _leftUpperArm = _body.Find("LeftUpperArm");
        _rightUpperArm = _body.Find("RightUpperArm");
        _leftUpperLeg = _body.Find("LeftUpperLeg");
        _rightUpperLeg = _body.Find("RightUpperLeg");
        _leftLowerArm = _body.Find("LeftLowerArm");
        _rightLowerArm = _body.Find("RightLowerArm");
        _leftLowerLeg = _body.Find("LeftLowerLeg");
        _rightLowerLeg = _body.Find("RightLowerLeg");
    }

    void Update()
    {
        if (_body == null || _cc == null) return;

        float speed = new Vector3(_cc.velocity.x, 0, _cc.velocity.z).magnitude;
        float normalizedSpeed = Mathf.Clamp01(speed / 8f);

        if (normalizedSpeed < 0.05f)
        {
            // Idle: reset to default, gentle breathing
            _timer = 0;
            ResetPose(Time.deltaTime * 5f);
            AnimateBreathing();
            return;
        }

        // Walking/Running
        float isRunning = speed > 5f ? runSwingMultiplier : 1f;
        float currentSwing = swingAmplitude * normalizedSpeed * isRunning;
        float currentSpeed = swingSpeed * (speed > 5f ? 1.3f : 1f);

        _timer += Time.deltaTime * currentSpeed;
        float sine = Mathf.Sin(_timer);
        float cosine = Mathf.Cos(_timer);

        // Arms swing opposite to legs
        float armSwing = sine * currentSwing;
        float legSwing = -sine * currentSwing;

        // Upper arms
        if (_leftUpperArm != null)
            _leftUpperArm.localRotation = Quaternion.Euler(armSwing, 0, 10);
        if (_rightUpperArm != null)
            _rightUpperArm.localRotation = Quaternion.Euler(-armSwing, 0, -10);

        // Lower arms (delayed swing)
        float lowerArmSwing = Mathf.Sin(_timer - 0.5f) * currentSwing * 0.5f;
        if (_leftLowerArm != null)
            _leftLowerArm.localRotation = Quaternion.Euler(Mathf.Max(0, lowerArmSwing), 0, 0);
        if (_rightLowerArm != null)
            _rightLowerArm.localRotation = Quaternion.Euler(Mathf.Max(0, -lowerArmSwing), 0, 0);

        // Upper legs
        if (_leftUpperLeg != null)
            _leftUpperLeg.localRotation = Quaternion.Euler(legSwing, 0, 0);
        if (_rightUpperLeg != null)
            _rightUpperLeg.localRotation = Quaternion.Euler(-legSwing, 0, 0);

        // Lower legs (knee bend)
        float kneeBend = Mathf.Max(0, -cosine * currentSwing * 0.6f);
        if (_leftLowerLeg != null)
            _leftLowerLeg.localRotation = Quaternion.Euler(sine > 0 ? kneeBend : 0, 0, 0);
        if (_rightLowerLeg != null)
            _rightLowerLeg.localRotation = Quaternion.Euler(sine < 0 ? kneeBend : 0, 0, 0);

        // Body bob
        float bob = Mathf.Abs(Mathf.Sin(_timer * 2f)) * bodyBobAmount * normalizedSpeed;
        _body.localPosition = _bodyOriginalPos + new Vector3(0, bob, 0);

        // Slight forward lean when running
        float lean = normalizedSpeed * leanAmount * (speed > 5f ? 1.5f : 1f);
        _body.localRotation = Quaternion.Euler(lean, 0, 0);
    }

    private void ResetPose(float lerp)
    {
        _body.localPosition = Vector3.Lerp(_body.localPosition, _bodyOriginalPos, lerp);
        _body.localRotation = Quaternion.Slerp(_body.localRotation, Quaternion.identity, lerp);

        ResetLimb(_leftUpperArm, Quaternion.Euler(0, 0, 10), lerp);
        ResetLimb(_rightUpperArm, Quaternion.Euler(0, 0, -10), lerp);
        ResetLimb(_leftUpperLeg, Quaternion.identity, lerp);
        ResetLimb(_rightUpperLeg, Quaternion.identity, lerp);
        ResetLimb(_leftLowerArm, Quaternion.identity, lerp);
        ResetLimb(_rightLowerArm, Quaternion.identity, lerp);
        ResetLimb(_leftLowerLeg, Quaternion.identity, lerp);
        ResetLimb(_rightLowerLeg, Quaternion.identity, lerp);
    }

    private void ResetLimb(Transform limb, Quaternion target, float lerp)
    {
        if (limb != null)
            limb.localRotation = Quaternion.Slerp(limb.localRotation, target, lerp);
    }

    private void AnimateBreathing()
    {
        float breath = Mathf.Sin(Time.time * 2f) * 0.005f;
        _body.localPosition = _bodyOriginalPos + new Vector3(0, breath, 0);
    }
}
