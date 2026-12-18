using UnityEngine;
using System;

public class ParticularHealthModel : IDamageable
{
    private float _currentHealth, _maxHealth;
    private Action _DeathSequence = null;

    public float CurrentHealth => _currentHealth;

    public ParticularHealthModel(float maxHealth, Action DeathSequence = null)
    {
        _maxHealth = maxHealth;
        _currentHealth = maxHealth;

        if(DeathSequence != null)
            _DeathSequence = DeathSequence;
    }

    public void TakeDamage(float damage)
    {
        _currentHealth -= damage;

        if(_currentHealth <= 0)
        {
            _currentHealth = 0;

            if(_DeathSequence != null) _DeathSequence.Invoke();
        }
    }

    public void Heal(float amount)
    {
        _currentHealth += amount;

        if(_currentHealth > _maxHealth)
            _currentHealth = _maxHealth;
    }

    public void ResetHealth()
    {
        _currentHealth = _maxHealth;
    }

    //Cambia la vida máxima (ej. un valor de Remote Config que llega después de crear el modelo). Conserva la proporción
    //de vida actual: con la vida llena queda llena con el nuevo máximo, y un modelo muerto sigue muerto.
    public void SetMaxHealth(float maxHealth)
    {
        float ratio = _maxHealth > 0f ? _currentHealth / _maxHealth : 1f;
        _maxHealth = maxHealth;
        _currentHealth = maxHealth * ratio;
    }
}