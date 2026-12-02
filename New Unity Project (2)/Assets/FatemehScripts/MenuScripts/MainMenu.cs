using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public GameObject modeMenu;
    TMPro.TMP_Text wallet;

    void OnEnable()
    {
        Coin_Counter.WalletChanged += RefreshWallet;
        RefreshWallet();
    }

    void OnDisable() { Coin_Counter.WalletChanged -= RefreshWallet; }

    void Start()
    {
        var shopButton = transform.Find("Shop Button");
        shopButton.GetComponent<Image>().color = Color.white;
        var shopLabel = shopButton.GetComponentInChildren<TMPro.TMP_Text>();
        shopLabel.text = "SHOP";
        shopLabel.color = new Color32(22, 23, 32, 255);
        shopLabel.fontSize = 69f;

        var tagline = transform.Find("Tagline")?.GetComponent<TMPro.TMP_Text>();
        if (tagline == null) return;
        wallet = Instantiate(tagline, transform);
        wallet.name = "Wallet Balance";
        wallet.fontSize = 54f;
        wallet.characterSpacing = 1f;
        var footer = wallet.rectTransform;
        footer.anchorMin = footer.anchorMax = footer.pivot = Vector2.zero;
        footer.sizeDelta = new Vector2(420f, 64f);
        footer.anchoredPosition = new Vector2(20f, 16f);
        wallet.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
        wallet.enableAutoSizing = false;


        wallet.raycastTarget = false;
        RefreshWallet();
    }

    void RefreshWallet()
    {
        if (wallet != null) wallet.text = "WALLET: " + Coin_Counter.WalletBalance;
    }

    public void StartRound() => UnityEngine.SceneManagement.SceneManager.LoadScene(1);

    public void PlayGame()
    {
        var back = modeMenu.transform.Find("Back Button").GetComponent<Button>();
        var start = modeMenu.transform.Find("Play Button").GetComponent<Button>();
        start.onClick = new Button.ButtonClickedEvent();
        start.onClick.AddListener(StartRound);
        var optionsBack = back.onClick;
        back.onClick = new Button.ButtonClickedEvent();
        back.onClick.AddListener(() =>
        {
            back.onClick = optionsBack;
            modeMenu.SetActive(false);
            gameObject.SetActive(true);
        });
        gameObject.SetActive(false);
        modeMenu.SetActive(true);
    }

    SkinPicker shop;

    public void OpenShop()
    {
        if (shop == null) shop = gameObject.AddComponent<SkinPicker>();
        var font = transform.Find("Shop Button").GetComponentInChildren<TMPro.TMP_Text>().font;
        shop.Open(font, SkinPicker.Collection.Shop);
    }
}
