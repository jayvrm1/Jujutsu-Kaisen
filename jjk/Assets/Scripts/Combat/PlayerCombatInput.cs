using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Reads player melee attack input (Left Mouse Button) and triggers MeleeCombat.
/// Kept separate from PlayerController to preserve existing movement and camera behavior.
/// </summary>
[RequireComponent(typeof(MeleeCombat))]
public class PlayerCombatInput : MonoBehaviour
{
    private MeleeCombat _combat;
    private CharacterHealth _health;

    void Awake()
    {
        _combat = GetComponent<MeleeCombat>();
        _health = GetComponent<CharacterHealth>();
    }

    void OnEnable()
    {
        if (_health != null)
        {
            _health.OnDefeated += HandleDefeated;
        }
    }

    void OnDisable()
    {
        if (_health != null)
        {
            _health.OnDefeated -= HandleDefeated;
        }
    }

    void Update()
    {
        if (CutsceneManager.IsCutsceneActive) return;
        if (_health != null && _health.IsDefeated)
        {
            return;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            _combat.TryAttack();
        }
    }

    private void HandleDefeated()
    {
        enabled = false;
    }

    public void ResetInput()
    {
        enabled = true;
    }
}
