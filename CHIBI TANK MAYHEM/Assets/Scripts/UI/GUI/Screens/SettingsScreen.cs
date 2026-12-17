using UnityEngine;
using GameOptions;

public class SettingsScreen : Screen, IServiceConsumer
{
    private ISettingsService _settings;
    private ISettingsSection[] _sections;

    public void BackToMainManu()
    {
        if(backScreen != null)
        {
            ScreenManager.Instance.DesactiveScreen();
            ScreenManager.Instance.ActiveScreen(backScreen);
        }
    }

    private void Awake() 
    {
        _sections = GetComponentsInChildren<ISettingsSection>(includeInactive: true);
    }

    public override void Activate()
    {
        base.Activate();

        if(TryResolveService())
            LoadIntoSections(_settings.Current);
    }

    public void ApplyChanges()
    {
        if(!TryResolveService()) return;

        // Copia de lo aplicado: cada sección vuelca solo lo suyo y el resto queda igual
        GameSettings clone = _settings.Current.Clone();

        foreach(ISettingsSection item in _sections)
            item.WriteTo(clone);
        
        _settings.Apply(clone);
    }

    public void ResetToDefaults()
    {
        LoadIntoSections(GameSettings.CreateDefault());
    }

    private void LoadIntoSections(GameSettings settings)
    {
        foreach(ISettingsSection item in _sections)
            item.Load(settings);
    }

    public bool TryResolveService()
    {
        return ServiceLocator.Instance.TryGet(out _settings);
    }
}