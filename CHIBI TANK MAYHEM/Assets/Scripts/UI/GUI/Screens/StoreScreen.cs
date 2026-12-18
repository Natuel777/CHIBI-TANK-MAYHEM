using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//Pantalla "Store" del menú principal. Muestra el saldo y una fila por ítem de ShopCatalog con su botón de comprar / equipar.
//Las filas se arman por código la primera vez que se abre la pantalla, copiando la fuente y el sprite del BackButton que ya está en la escena,
//así que no hay nada más que cablear en el Inspector: el catálogo manda.
public class StoreScreen : Screen
{
    private class Row
    {
        public ShopItem Item;
        public TMP_Text Title;
        public TMP_Text Price;
        public Button Button;
        public TMP_Text ButtonLabel;
    }

    private readonly List<Row> _rows = new List<Row>();
    private TMP_Text _balanceText, _statusText;
    private bool _built;

    public void BackToMainManu()
    {
        if(backScreen == null) return;

        ScreenManager.Instance.DesactiveScreen();
        ScreenManager.Instance.ActiveScreen(backScreen);
    }

    private void OnEnable()
    {
        BuildUiIfNeeded();
        SaveService.Changed += Refresh;
        Refresh();
        SetStatus("");
        SyncWithCloud();
    }

    private void OnDisable()
    {
        SaveService.Changed -= Refresh;
    }

    private async void SyncWithCloud()
    {
        await SaveService.EnsureLoadedAsync();

        //La pantalla pudo cerrarse o la escena cambiar mientras esperábamos.
        if(this == null || !isActiveAndEnabled) return;

        Refresh();

        if(!SaveService.CloudSynced)
            SetStatus("Cloud Save unavailable. Your progress is kept on this device.");
    }

    #region Actions
    private async void OnRowClicked(ShopItem item)
    {
        if(!SaveService.IsOwned(item.Id))
        {
            bool purchased = await SaveService.TryPurchaseAsync(item.Id);

            if(this == null) return;

            SetStatus(purchased ? $"Purchased {item.DisplayName}!" : "Not enough coins.");
            return;
        }

        if(item.Type != ShopItemType.Skin) return;

        bool wasEquipped = SaveService.EquippedSkin == item.Id;
        await SaveService.SetEquippedSkinAsync(wasEquipped ? "" : item.Id);

        if(this == null) return;

        SetStatus(wasEquipped ? "Skin removed." : $"{item.DisplayName} equipped.");
    }

    private void Refresh()
    {
        if(!_built) return;

        _balanceText.text = $"Coins: {SaveService.Currency}";

        foreach(Row row in _rows)
        {
            ShopItem item = row.Item;
            bool owned = SaveService.IsOwned(item.Id);
            bool equipped = item.Type == ShopItemType.Skin && SaveService.EquippedSkin == item.Id;

            row.Title.text = $"{item.DisplayName}{(equipped ? "  (equipped)" : "")}\n<size=65%>{item.Description}</size>";
            row.Price.text = owned ? "OWNED" : $"{item.Price} coins";

            if(!owned)
            {
                row.ButtonLabel.text = "Buy";
                row.Button.interactable = SaveService.Currency >= item.Price;
            }

            else if(item.Type == ShopItemType.Skin)
            {
                row.ButtonLabel.text = equipped ? "Unequip" : "Equip";
                row.Button.interactable = true;
            }

            else
            {
                row.ButtonLabel.text = "Active";
                row.Button.interactable = false;
            }
        }
    }

    private void SetStatus(string message)
    {
        if(_statusText != null)
            _statusText.text = message;
    }
    #endregion

    #region UI construction
    private void BuildUiIfNeeded()
    {
        if(_built) return;

        _built = true;

        //El BackButton existente es la referencia de estilo (fuente, material del texto y sprite del botón).
        TMP_Text styleText = GetComponentInChildren<TMP_Text>(true);
        Button styleButton = GetComponentInChildren<Button>(true);
        Image styleImage = styleButton != null ? styleButton.GetComponent<Image>() : null;

        //Franja central de la pantalla. Deja libre la esquina inferior derecha, donde está el BackButton.
        RectTransform panel = CreateRect("ShopPanel", transform);
        panel.anchorMin = new Vector2(0.1f, 0.2f);
        panel.anchorMax = new Vector2(0.78f, 0.95f);
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
        panel.SetAsFirstSibling();

        VerticalLayoutGroup column = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        column.spacing = 14f;
        column.childAlignment = TextAnchor.UpperCenter;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;

        TMP_Text title = CreateText("Title", panel, styleText, 80f, TextAlignmentOptions.Center);
        title.text = "STORE";
        SetPreferredHeight(title.gameObject, 100f);

        _balanceText = CreateText("Balance", panel, styleText, 52f, TextAlignmentOptions.Center);
        SetPreferredHeight(_balanceText.gameObject, 70f);

        foreach(ShopItem item in ShopCatalog.Items)
            _rows.Add(CreateRow(panel, item, styleText, styleImage));

        _statusText = CreateText("Status", panel, styleText, 34f, TextAlignmentOptions.Center);
        SetPreferredHeight(_statusText.gameObject, 60f);
    }

    private Row CreateRow(Transform parent, ShopItem item, TMP_Text styleText, Image styleImage)
    {
        RectTransform rowRect = CreateRect($"Row_{item.Id}", parent);
        SetPreferredHeight(rowRect.gameObject, 120f);

        Image background = rowRect.gameObject.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.25f);

        HorizontalLayoutGroup line = rowRect.gameObject.AddComponent<HorizontalLayoutGroup>();
        line.padding = new RectOffset(20, 20, 10, 10);
        line.spacing = 20f;
        line.childAlignment = TextAnchor.MiddleCenter;
        line.childControlWidth = true;
        line.childControlHeight = true;
        line.childForceExpandWidth = false;
        line.childForceExpandHeight = true;

        Row row = new Row { Item = item };

        row.Title = CreateText("Name", rowRect, styleText, 42f, TextAlignmentOptions.Left);
        row.Title.enableAutoSizing = true;
        row.Title.fontSizeMin = 16f;
        row.Title.fontSizeMax = 42f;
        row.Title.GetComponent<LayoutElement>().flexibleWidth = 1f;

        row.Price = CreateText("Price", rowRect, styleText, 36f, TextAlignmentOptions.Center);
        row.Price.GetComponent<LayoutElement>().preferredWidth = 210f;

        row.Button = CreateButton("BuyButton", rowRect, styleText, styleImage, out row.ButtonLabel);
        row.Button.GetComponent<LayoutElement>().preferredWidth = 250f;
        row.Button.onClick.AddListener(() => OnRowClicked(item));

        return row;
    }

    private Button CreateButton(string name, Transform parent, TMP_Text styleText, Image styleImage, out TMP_Text label)
    {
        RectTransform buttonRect = CreateRect(name, parent);
        buttonRect.gameObject.AddComponent<LayoutElement>();

        Image image = buttonRect.gameObject.AddComponent<Image>();
        image.color = new Color(0.12f, 0.12f, 0.12f, 0.9f);

        if(styleImage != null && styleImage.sprite != null)
        {
            image.sprite = styleImage.sprite;
            image.type = Image.Type.Sliced;
        }

        Button button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        label = CreateText("Label", buttonRect, styleText, 40f, TextAlignmentOptions.Center);
        RectTransform labelRect = (RectTransform)label.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        return button;
    }

    private TMP_Text CreateText(string name, Transform parent, TMP_Text styleText, float fontSize, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.gameObject.AddComponent<LayoutElement>();

        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();

        if(styleText != null)
        {
            text.font = styleText.font;
            text.fontSharedMaterial = styleText.fontSharedMaterial;
        }

        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false; //Que el texto no tape los clics del botón.

        return text;
    }

    private RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void SetPreferredHeight(GameObject go, float height)
    {
        LayoutElement element = go.GetComponent<LayoutElement>();

        if(element == null)
            element = go.AddComponent<LayoutElement>();

        element.preferredHeight = height;
    }
    #endregion
}
