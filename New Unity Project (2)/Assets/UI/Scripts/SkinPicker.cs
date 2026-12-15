using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class SkinPicker : MonoBehaviour
{
    static readonly Color Ink = new Color32(22, 23, 32, 255);
    static readonly Color Yellow = new Color32(255, 211, 0, 255);
    static readonly Dictionary<string, string> AbilityGuide = new Dictionary<string, string>
    {
        { "Classic", "Hold to fire a steady stream of shots straight up." },
        { "Mint", "Mint drops twice as often on average. Pick it up to slow enemies for 10s." },
        { "Gas", "Gas drops twice as often on average. Pick it up for 10s of rapid triple shots." },
        { "Herbs", "Double the chance of a ghost appearing. Catch one for a 10s shield." },
        { "Persian", "Plays Iranian music. Mint and gas drop 50% more often on average. Ghost chance is 50% higher." },
        { "Ayran", "Foam spills from both sides of the cup and hits enemies below." },
        { "Water", "Sometimes fires a stream of water shots that rain back down." },
        { "Juice", "Each shot has a 20% chance to fire a seed that breaks any can or cube in one hit." },
        { "Tea", "Tea refills every 30s. Listen for the chime, then tap the full glass. Uncle eats cans and sugar cubes, then drops coins: 1 per cube, 2 per zero can, 4 per regular can." },
        { "Milkshake", "Each volley has a 20% chance to fire cherries. A cherry bursts on impact, breaking nearby cans and sugar cubes." },
        { "Milk", "A little milk carton flies a figure eight and keeps firing in all 8 directions until it leaves." }
    };
    readonly List<GameObject> hidden = new List<GameObject>();
    readonly List<Image> cards = new List<Image>();
    readonly List<GameObject> marks = new List<GameObject>();
    readonly List<GameObject> locks = new List<GameObject>();
    TMP_Text wallet, purchaseMessage;
    RectTransform confirmation;
    TMP_Text purchaseQuestion;
    Image purchasePreview;
    string pendingSkin;
    RectTransform page;
    RectTransform grid, guide;
    ScrollRect guideScroll;
    TMP_FontAsset font;
    Sprite buttonSprite;

    public enum Collection { Doogh, Soda, Backgrounds, Categories, Shop, Sugar, Enemies }

    readonly HashSet<string> selectedEnemies = new HashSet<string>();
    Collection collection;
    bool IsSoda => collection == Collection.Soda;
    bool IsSugar => collection == Collection.Sugar;
    bool IsEnemy => IsSoda || IsSugar;
    EnemySkinCollection EnemyChoices => IsSugar ? SodaSkins.Cubes : SodaSkins.Cans;
    bool IsDoogh => collection == Collection.Doogh;
    string[] Ids => IsDoogh ? DooghSkins.Ids : IsEnemy ? EnemyChoices.Ids : DooghBackgrounds.Ids;
    string[] Names => IsDoogh ? DooghSkins.Names : IsEnemy ? EnemyChoices.Names : DooghBackgrounds.Names;
    CosmeticInventory Inventory => IsDoogh ? DooghSkins.Inventory : IsEnemy ? EnemyChoices.Inventory : DooghBackgrounds.Inventory;
    bool IsOwned(string id) => Inventory.IsOwned(id);
    int Price(string id) => Inventory.Price(id);

    Sprite Preview(string id) => IsDoogh ? DooghSkins.Art(id) : IsSugar ? Resources.Load<Sprite>("SugarSkins/" + id) : IsSoda ? SodaSkins.Art(id) : DooghBackgrounds.Preview(id);

    public void Open(TMP_FontAsset menuFont, Collection show = Collection.Doogh)
    {
        collection = show;
        font = menuFont;
        if (IsEnemy)
        {
            selectedEnemies.Clear();
            selectedEnemies.UnionWith(EnemyChoices.EnabledSkins());
        }
        if (page == null) Build();
        hidden.Clear();
        foreach (Transform child in transform)
        {
            if (child == page || !child.gameObject.activeSelf) continue;
            hidden.Add(child.gameObject);
            child.gameObject.SetActive(false);
        }
        page.gameObject.SetActive(true);
        grid.gameObject.SetActive(true);
        if (guide != null) guide.gameObject.SetActive(false);
        if (purchaseMessage != null) purchaseMessage.text = "";
        if (purchaseMessage != null) Refresh();
    }

    public bool Close()
    {
        if (page == null || !page.gameObject.activeSelf) return false;
        if (IsEnemy && isActiveAndEnabled)
        {
            if (selectedEnemies.Count == 0)
            {
                purchaseMessage.text = IsSugar ? "SELECT AT LEAST ONE SUGAR SKIN" : "SELECT AT LEAST ONE SODA SKIN";
                return true;
            }
            EnemyChoices.SaveEnabled(selectedEnemies);
        }
        CancelPhoto();
        pendingSkin = null;
        if (confirmation != null) confirmation.gameObject.SetActive(false);
        page.gameObject.SetActive(false);
        foreach (var item in hidden) if (item != null) item.SetActive(true);
        hidden.Clear();
        return true;
    }

    void OnEnable() => Coin_Counter.WalletChanged += RefreshWallet;

    void OnDisable()
    {
        Coin_Counter.WalletChanged -= RefreshWallet;
        Close();
    }

    void RefreshWallet()
    {
        if (wallet != null) wallet.text = "WALLET: " + Coin_Counter.WalletBalance;
    }

    void Build()
    {
        buttonSprite = transform.Find("Shop Button").GetComponent<Image>().sprite;
        page = Rect(collection + " Picker", transform, 0, 0, 0, 0);
        page.anchorMin = Vector2.zero;
        page.anchorMax = Vector2.one;
        page.offsetMin = page.offsetMax = Vector2.zero;
        page.gameObject.AddComponent<Image>().color = Color.clear;
        grid = Rect("Skin Selection", page, 0, 0, 0, 0);
        if (collection == Collection.Categories || collection == Collection.Shop || collection == Collection.Enemies)
        {
            bool shop = collection == Collection.Shop;
            if (shop)
            {
                Heading(grid, "SHOP", 600, 820, 200, 160);
                AddCategory("SKINS", 195, Collection.Categories);
                AddCategory("BACKGROUNDS", 18, Collection.Backgrounds);
            }
            else if (collection == Collection.Enemies)
            {
                Heading(grid, "ENEMY SKINS", 600, 820, 200, 125);
                AddIconCard("Soda", -166, Collection.Soda);
                AddIconCard("Sugar", 166, Collection.Sugar);
            }
            else
            {
                Heading(grid, "SKINS", 600, 820, 200, 160);
                AddIconCard("Doogh", -166, Collection.Doogh);
                AddIconCard("Soda", 166, Collection.Enemies);
            }
            MenuButton(grid, "Back Button", "BACK", 0, -575, 350, 91, 54, () => Close());
            return;
        }

        string title = IsDoogh ? "DOOGH SKINS" : IsSugar ? "SUGAR SKINS" : IsSoda ? "SODA SKINS" : "BACKGROUND";
        Heading(grid, title, 558, IsDoogh ? 440 : 800, 140, IsDoogh ? 84 : 114);
        wallet = Text(grid, "Wallet", 0, 451, 650, 54, 43, Ink);
        if (IsDoogh) MenuButton(grid, "Guide Button", "GUIDE", 315, 525, 172, 80, 44, () => ShowGuide(true));
        bool scrollCards = IsDoogh || browsingCollection;
        var cardList = scrollCards ? BuildScrollableCards() : grid;
        var chainSprite = DooghSkins.Art("ChainLock");
        for (int i = 0; i < Ids.Length; i++)
        {
            string id = Ids[i];
            float x = (i % 3 - 1) * 275;
            int row = i / 3;
            if (IsSoda && row == 1 && Ids.Length == 4) x = 0;
            float y = scrollCards ? -144 - row * 290 : 210 - row * 290;
            var card = Rect(id, cardList, x, y, 253, 263);
            if (scrollCards)
            {
                card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
                card.anchoredPosition = new Vector2(x, y);
            }
            var bg = card.gameObject.AddComponent<Image>();
            bg.sprite = buttonSprite;
            cards.Add(bg);
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            string displayName = Names[i];
            btn.onClick.AddListener(() => Choose(id, displayName));
            float previewWidth = IsDoogh && id == "Classic" ? 236f : 208f;
            var art = Rect("Preview", card, 0, 14, previewWidth, 158).gameObject.AddComponent<Image>();
            art.sprite = Preview(id);
            art.preserveAspect = true;
            art.raycastTarget = false;
            Text(card, browsingCollection ? PersianText.Fix(Names[i].Replace('ي', 'ی').Replace('ك', 'ک').Replace('ى', 'ی')) : Names[i], -2, -86, 205, 52, 34, Ink).richText = false;
            marks.Add(Text(card, IsEnemy ? "[X] ON" : "SELECTED", 0, 103, 142, 30, 26, Ink).gameObject);
            if (IsEnemy) Text(card, "[ ] OFF", 0, 103, 142, 30, 26, Ink);
            var locked = Rect("Locked", card, 0, 0, 253, 263);
            locks.Add(locked.gameObject);
            if (id != "Classic")
            {
                var chain = Rect("Chain", locked, 0, 5, 187, 69).gameObject.AddComponent<Image>();
                chain.sprite = chainSprite;
                chain.preserveAspect = true;
                chain.raycastTarget = false;
                var tag = Rect("Price", locked, 0, 98, 150, 36);
                var priceTag = tag.gameObject.AddComponent<Image>();
                priceTag.color = Ink;
                priceTag.raycastTarget = false;
                Text(tag, "BUY  " + Price(id), 0, 0, 144, 36, 29, Yellow);
            }
        }
        if (browsingCollection) AddPhotoCard(cardList, Ids.Length);
        if (IsEnemy)
            Text(grid, IsSugar ? "TAP AN OWNED CUBE TO TURN IT ON OR OFF" : "TAP AN OWNED CAN TO TURN IT ON OR OFF", 0, -315, 820, 78, 40, Ink);
        purchaseMessage = Text(grid, "", 0, -476, 810, 50, 36, Ink);
        MenuButton(grid, "Back Button", "BACK", 0, -575, 350, 91, 54, () => Close());
        if (IsDoogh) BuildGuide();
        BuildConfirmation();
    }

    RectTransform BuildScrollableCards()
    {
        var viewport = Rect("Doogh Card Viewport", grid, 0, -15, 820, 860);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();

        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 60f;

        int rows = (Ids.Length + (browsingCollection ? 1 : 0) + 2) / 3;
        var content = Rect("Doogh Cards", viewport, 0, 0, 820, rows * 290);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        scroll.content = content;

        var track = Rect("Doogh Scrollbar", grid, 426, -15, 14, 860);
        track.gameObject.AddComponent<Image>().color = new Color32(22, 23, 32, 85);
        var slidingArea = Rect("Sliding Area", track, 0, 0, 0, 0);
        slidingArea.anchorMin = Vector2.zero;
        slidingArea.anchorMax = Vector2.one;
        var handle = Rect("Handle", slidingArea, 0, 0, 0, 0);
        var thumb = handle.gameObject.AddComponent<Image>();
        thumb.color = Yellow;
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = thumb;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return content;
    }

    TMP_Text Heading(Transform parent, string caption, float y, float width, float height, float size)
    {
        var style = transform.Find("Title").GetComponent<TMP_Text>();
        var label = Text(parent, caption, 0, y, width, height, size, Yellow);
        label.font = style.font;
        label.fontSharedMaterial = style.fontSharedMaterial;
        label.characterSpacing = 4f;
        label.rectTransform.localRotation = Quaternion.Euler(0, 0, 3f);
        return label;
    }

    static void AddIcon(Transform parent, string icon, float size, float x = 0, float y = 0)
    {
        var image = Rect(icon + " Icon", parent, x, y, size, size).gameObject.AddComponent<Image>();
        image.sprite = Resources.Load<Sprite>("ShopIcons/" + icon);
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    void AddIconCard(string icon, float x, Collection target)
    {
        var picker = gameObject.AddComponent<SkinPicker>();
        var card = Rect(icon + " Skins Button", grid, x, 115, 270, 320);
        var frame = card.gameObject.AddComponent<Image>();
        frame.color = Yellow;
        var face = Rect("Face", card, 0, 0, 250, 300);
        face.gameObject.AddComponent<Image>().color = Color.white;
        if (target == Collection.Enemies)
        {
            AddIcon(face, "Soda", 177, -46, 16);
            AddIcon(face, "Sugar", 116, 52, -40);
        }
        else AddIcon(face, icon, 220);
        var button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;
        button.onClick.AddListener(() => picker.Open(font, target));
    }

    void AddCategory(string caption, float y, Collection target)
    {
        var picker = gameObject.AddComponent<SkinPicker>();
        MenuButton(grid, caption + " Button", caption, 0, y, 560, 110, 62, () => picker.Open(font, target));
    }

    void Choose(string id, string displayName)
    {
        if (browsingCollection && DooghBackgrounds.IsCustom(id))
        {
            OpenPhoto(id, displayName);
            return;
        }
        if (IsOwned(id))
        {
            if (IsEnemy)
            {
                if (!selectedEnemies.Remove(id)) selectedEnemies.Add(id);
            }
            else Inventory.Select(id);
            purchaseMessage.text = "";
            Refresh();
            return;
        }
        int price = Price(id);
        if (Coin_Counter.WalletBalance < price)
        {
            ShowShortfall(price);
            return;
        }
        pendingSkin = id;
        purchasePreview.sprite = Preview(id);
        purchaseQuestion.text = "BUY " + PersianText.Fix(displayName) + "\nFOR " + price + " COINS?";
        grid.gameObject.SetActive(false);
        confirmation.gameObject.SetActive(true);
    }

    void BuildConfirmation()
    {
        confirmation = Rect("Confirm Skin Purchase", page, 0, 0, 0, 0);
        Heading(confirmation, "CONFIRM PURCHASE", 390, 800, 130, 94);
        purchasePreview = Rect("Preview", confirmation, 0, 115, 330, 260).gameObject.AddComponent<Image>();
        purchasePreview.preserveAspect = true;
        purchasePreview.raycastTarget = false;
        purchaseQuestion = Text(confirmation, "Purchase Question", 0, -152, 790, 186, 60, Ink);
        // Put the actions below all skin cards so a second tap on a card cannot confirm.
        MenuButton(confirmation, "Back Button", "CANCEL", -166, -490, 286, 96, 47, CancelPurchase);
        MenuButton(confirmation, "Buy Button", "BUY", 166, -490, 286, 96, 52, ConfirmPurchase);
        confirmation.gameObject.SetActive(false);
    }

    void CancelPurchase()
    {
        pendingSkin = null;
        purchaseMessage.text = "";
        confirmation.gameObject.SetActive(false);
        grid.gameObject.SetActive(true);
    }

    void ConfirmPurchase()
    {
        string id = pendingSkin;
        if (id == null) return;
        CancelPurchase();
        if (IsEnemy ? Inventory.TryBuy(id) : Inventory.TryBuyAndSelect(id))
            purchaseMessage.text = IsSugar ? "PURCHASED. TAP THE CUBE TO ENABLE IT." : IsSoda ? "PURCHASED. TAP THE CAN TO ENABLE IT." : "PURCHASED AND EQUIPPED";
        else
            ShowShortfall(Price(id));
        Refresh();
    }

    void ShowShortfall(int price)
    {
        purchaseMessage.text = "NEED " + (price - Coin_Counter.WalletBalance) + " MORE COINS";
    }

    void BuildGuide()
    {
        guide = Rect("Skin Guide", page, 0, 0, 0, 0);
        guide.anchorMin = Vector2.zero;
        guide.anchorMax = Vector2.one;
        guide.offsetMin = guide.offsetMax = Vector2.zero;
        var top = new Vector2(0.5f, 1f);
        var heading = Heading(guide, "SKIN GUIDE", -80, 780, 120, 101).rectTransform;
        heading.anchorMin = heading.anchorMax = top;

        var viewport = Rect("Guide List", guide, 0, 0, 802, 0);
        viewport.anchorMin = new Vector2(0.5f, 0f);
        viewport.anchorMax = top;
        viewport.offsetMin = new Vector2(-401, 152);
        viewport.offsetMax = new Vector2(401, -149);
        viewport.gameObject.AddComponent<Image>().color = new Color32(207, 226, 237, 255);
        viewport.gameObject.AddComponent<RectMask2D>();
        guideScroll = viewport.gameObject.AddComponent<ScrollRect>();
        guideScroll.viewport = viewport;
        guideScroll.horizontal = false;
        guideScroll.vertical = true;
        guideScroll.movementType = ScrollRect.MovementType.Clamped;
        guideScroll.scrollSensitivity = 60f;
        var content = Rect("Entries", viewport, 0, 0, 802, 0);
        content.anchorMin = content.anchorMax = content.pivot = top;
        content.anchoredPosition = Vector2.zero;
        guideScroll.content = content;

        float usedHeight = 0f;
        for (int i = 0; i < Ids.Length; i++)
        {
            string id = Ids[i];
            if (i > 0) usedHeight += 14f;
            var row = Rect(id, content, 0, 0, 802, 0);
            row.anchorMin = row.anchorMax = row.pivot = top;
            row.anchoredPosition = new Vector2(0, -usedHeight);
            row.gameObject.AddComponent<Image>().color = Color.white;
            var art = Rect("Preview", row, -327, 0, 110, 120).gameObject.AddComponent<Image>();
            art.sprite = Preview(id);
            art.preserveAspect = true;
            art.raycastTarget = false;
            const float textWidth = 630f;
            var title = Text(row, Names[i], 65, -16, textWidth, 65, 54, Ink);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = title.rectTransform.pivot = top;
            title.alignment = TextAlignmentOptions.TopLeft;
            var detail = Text(row, AbilityGuide[id], 65, -83, textWidth, 0, 44, Ink);
            detail.rectTransform.anchorMin = detail.rectTransform.anchorMax = detail.rectTransform.pivot = top;
            detail.textWrappingMode = TMPro.TextWrappingModes.Normal;
            detail.enableAutoSizing = false;
            detail.alignment = TextAlignmentOptions.TopLeft;
            float textHeight = Mathf.Ceil(detail.GetPreferredValues(detail.text, textWidth, Mathf.Infinity).y) + 4f;
            detail.rectTransform.sizeDelta = new Vector2(textWidth, textHeight);
            float height = 83f + textHeight + 20f;
            row.sizeDelta = new Vector2(802, height);
            usedHeight += height;
        }
        content.sizeDelta = new Vector2(802, usedHeight);
        var back = MenuButton(guide, "Back Button", "BACK", 0, 76, 350, 91, 54, () => ShowGuide(false));
        back.anchorMin = back.anchorMax = new Vector2(0.5f, 0f);
    }

    void ShowGuide(bool show)
    {
        grid.gameObject.SetActive(!show);
        guide.gameObject.SetActive(show);
        if (show)
        {
            guideScroll.StopMovement();
            guideScroll.verticalNormalizedPosition = 1f;
        }
    }

    RectTransform MenuButton(Transform parent, string name, string caption, float x, float y,
        float width, float height, float size, UnityEngine.Events.UnityAction action)
    {
        var rect = Rect(name, parent, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = buttonSprite;
        bool back = caption == "BACK" || caption == "CANCEL";
        image.color = back ? Ink : Color.white;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Text(rect, caption, 0, 0, width - 16, height - 8, size, back ? Color.white : Ink);
        return rect;
    }

    void Refresh()
    {
        RefreshWallet();
        string current = IsEnemy ? null : Inventory.Current;
        for (int i = 0; i < cards.Count; i++)
        {
            bool selected = IsEnemy ? selectedEnemies.Contains(Ids[i]) : Ids[i] == current;
            cards[i].color = selected ? Yellow : Color.white;
            marks[i].SetActive(selected);
            bool owned = IsOwned(Ids[i]);
            locks[i].SetActive(!owned);
            if (IsEnemy) cards[i].transform.Find("[ ] OFF").gameObject.SetActive(owned && !selected);
        }
    }

    TMP_Text Text(Transform parent, string value, float x, float y, float w, float h, float size, Color color)
    {
        var label = Rect(value, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * 0.78f;
        label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        label.color = color;
        if (parent == confirmation || (parent == grid && y < 0))
        {
            var tagline = transform.Find("Tagline").GetComponent<TMP_Text>();
            label.fontSharedMaterial = tagline.fontSharedMaterial;
            label.color = Color.white;
        }
        label.raycastTarget = false;
        return label;
    }

    static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.gameObject.layer = parent.gameObject.layer;
        rt.SetParent(parent, false);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
        return rt;
    }
}
