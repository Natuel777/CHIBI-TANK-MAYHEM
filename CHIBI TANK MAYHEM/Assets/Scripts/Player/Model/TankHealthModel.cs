using UnityEngine;
using System;
using System.Collections.Generic;

public class TankHealthModel : IServiceConsumer
{
    #region Health Models
    public ParticularHealthModel bodyHealth;
    public ParticularHealthModel headHealth;
    public ParticularHealthModel turretHealth;
    public ParticularHealthModel trailLFTHealth;
    public ParticularHealthModel trailRGTHealth;
    #endregion

    private List<ParticularHealthModel> _healthModels = new List<ParticularHealthModel>();
    private bool _isDead = false;
    private IGameManager _gameManager;

    public TankHealthModel(float bodyMaxHealth, float headMaxHealth, float turretMaxHealth, float trailLFTMaxHealth, float trailRGTMaxHealth)
    {
        #region Health Model Initialization
        bodyHealth = new ParticularHealthModel(bodyMaxHealth);
        headHealth = new ParticularHealthModel(headMaxHealth);
        turretHealth = new ParticularHealthModel(turretMaxHealth, PlayerEvents.PlayerTankTurretDestroyed);
        trailLFTHealth = new ParticularHealthModel(trailLFTMaxHealth, PlayerEvents.PlayerTankTrailLFTDestroyed);
        trailRGTHealth = new ParticularHealthModel(trailRGTMaxHealth, PlayerEvents.PlayerTankTrailRGTDestroyed);
        #endregion

        #region Event Subscription
        PlayerEvents.PlayerTankDeath += Death;
        PlayerEvents.PlayerTankBodyTakesDamage += bodyHealth.TakeDamage;
        PlayerEvents.PlayerTankHeadTakesDamage += headHealth.TakeDamage;
        PlayerEvents.PlayerTankTurretTakesDamage += turretHealth.TakeDamage;
        PlayerEvents.PlayerTankTrailLFTTakesDamage += trailLFTHealth.TakeDamage;
        PlayerEvents.PlayerTankTrailRGTTakesDamage += trailRGTHealth.TakeDamage;

        PlayerEvents.PlayerTankBodyHeals += bodyHealth.Heal;
        PlayerEvents.PlayerTankHeadHeals += headHealth.Heal;
        PlayerEvents.PlayerTankTurretHeals += turretHealth.Heal;
        PlayerEvents.PlayerTankTrailLFTHeals += trailLFTHealth.Heal;
        PlayerEvents.PlayerTankTrailRGTHeals += trailRGTHealth.Heal;
        #endregion

        _healthModels.Add(bodyHealth);
        _healthModels.Add(headHealth);
        _healthModels.Add(turretHealth);
        _healthModels.Add(trailLFTHealth);
        _healthModels.Add(trailRGTHealth);
    }

    public void ArtificialUpdate()
    {
        if(_isDead) return;

        foreach(ParticularHealthModel item in _healthModels)
        {
            if(item.CurrentHealth > 0) return;
        }

        _isDead = true;
        PlayerEvents.PlayerTankDeath.Invoke();
    }

    public void BodyTakeDamage(float damage) => PlayerEvents.PlayerTankBodyTakesDamage.Invoke(damage);

    public void HeadTakeDamage(float damage) => PlayerEvents.PlayerTankHeadTakesDamage.Invoke(damage);

    public void TurretTakeDamage(float damage) => PlayerEvents.PlayerTankTurretTakesDamage.Invoke(damage);

    public void TrailLFTTakeDamage(float damage) => PlayerEvents.PlayerTankTrailLFTTakesDamage.Invoke(damage);

    public void TrailRGTTakeDamage(float damage) => PlayerEvents.PlayerTankTrailRGTTakesDamage.Invoke(damage);

    public void BodyHeal(float amount) => PlayerEvents.PlayerTankBodyHeals.Invoke(amount);

    public void HeadHeal(float amount) => PlayerEvents.PlayerTankHeadHeals.Invoke(amount);

    public void TurretHeal(float amount) => PlayerEvents.PlayerTankTurretHeals.Invoke(amount);

    public void TrailLFTHeal(float amount) => PlayerEvents.PlayerTankTrailLFTHeals.Invoke(amount);

    public void TrailRGTHeal(float amount) => PlayerEvents.PlayerTankTrailRGTHeals.Invoke(amount);

    private void Death()
    {
        if(!TryResolveService()) return;

        _gameManager.SetTimeScale(false);
    }

    public bool TryResolveService()
    {
        if(_gameManager != null) return true;

        return ServiceLocator.Instance.TryGet(out _gameManager);
    }
}
