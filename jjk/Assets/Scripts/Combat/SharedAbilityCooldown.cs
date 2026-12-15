using UnityEngine;

/// <summary>
/// Reusable shared cooldown enforcing a minimum gap (default 3 seconds)
/// between consecutive special ability activations on a fighter.
/// Individual ability cooldowns and basic melee attacks remain independent.
/// </summary>
public class SharedAbilityCooldown : MonoBehaviour
{
    [SerializeField] private float globalGapSeconds = 3.0f;

    private float _readyTime;

    public float Duration => globalGapSeconds;
    public float Remaining => Mathf.Max(0f, _readyTime - Time.time);
    public bool IsReady => !CutsceneManager.IsCutsceneActive && Time.time >= _readyTime;

    public void Trigger()
    {
        _readyTime = Time.time + globalGapSeconds;
    }

    public void ResetCooldown()
    {
        _readyTime = 0f;
    }
}
