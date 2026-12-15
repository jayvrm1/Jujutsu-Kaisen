using System;
using UnityEngine;

public class CharacterHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public float currentHealth;

    public bool IsDefeated => currentHealth <= 0f;

    public event Action<float> OnDamaged;
    public event Action OnDefeated;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    void Start()
    {
        if (currentHealth <= 0f && maxHealth > 0f)
        {
            currentHealth = maxHealth;
        }
    }

    public void TakeDamage(float damage)
    {
        if (IsDefeated || damage <= 0f)
        {
            return;
        }

        currentHealth = Mathf.Max(0f, currentHealth - damage);
        Debug.Log(gameObject.name + " Health: " + currentHealth);
        OnDamaged?.Invoke(damage);

        if (currentHealth <= 0f)
        {
            Debug.Log(gameObject.name + " defeated!");
            OnDefeated?.Invoke();
        }
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
    }
}