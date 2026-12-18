using UnityEngine;
using System;
using TMPro;
using UnityEngine.UI;

[Serializable]
public class LevelTimer : IServiceConsumer
{
    [SerializeField] private TMP_Text _victoryText, _timerText;
    [SerializeField] private Image _winScreen;
    [SerializeField] private CanvasGroup _winScreenGroup;
    //[SerializeField] private float _levelDuration = 180f;
    [SerializeField] private Color _victoryColor, _defeatColor;

    private float _timer;
    private IPlayer _player;
    private IGameManager _gameManager;
    private bool _matchFinished = false;

    public void Initialize()
    {
        SetScreenVisible(false);
        PlayerEvents.PlayerTankDeath += OnDefeat;
    }

    public void ArtificialStart()
    {
        _timer = GameConfig.LevelDuration;
        TryResolveService();
    }

    public void Tick(float deltaTime)
    {
        if(_matchFinished) return;

        _timer -= deltaTime;
        _timerText.text = FormatTime(_timer);

        if(!TryResolveService() || !TryResolveGameManager()) return;

        if(_timer <= 0f)
        {
            if(_player.PlayerIsDead && !_gameManager.PlayerIsAlreadyDead)
                OnDefeat();

            else OnVictory();
        }
    }

    public void OnDefeat()
    {
        _winScreen.color = _defeatColor;
        SetScreenVisible(true);
        _victoryText.text = GameConfig.DefeatText;
        _matchFinished = true;
    }

    private void OnVictory()
    {
        _winScreen.color = _victoryColor;
        SetScreenVisible(true);
        _victoryText.text = $"{GameConfig.VictoryText}\n<size=40%>+{ShopCatalog.VictoryReward} coins</size>";
        _matchFinished = true;

        //Recompensa por ganar el nivel: se suma a las monedas y se guarda (archivo local + Cloud Save).
        _ = SaveService.AddCurrencyAsync(ShopCatalog.VictoryReward);
    }

    private void SetScreenVisible(bool visible)
    {
        _winScreenGroup.alpha = visible ? 1f : 0f;
        _winScreenGroup.interactable = visible;
        _winScreenGroup.blocksRaycasts = visible;
    }

    private static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        return $"{totalSeconds / 60}:{totalSeconds % 60:00}";
    }

    public bool TryResolveService()
    {
        if(_player != null) return true;

        return ServiceLocator.Instance.TryGet(out _player);
    }

    public bool TryResolveGameManager()
    {
        if(_gameManager != null) return true;

        return ServiceLocator.Instance.TryGet(out _gameManager);
    }
}