using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using System.Collections.Generic;

// The comic "GAME OVER" card shown when the player loses.
public class GameOverView : MonoBehaviour
{
    public TMP_Text nameText;
    public TMP_Text scoreText;
    public TMP_Text bestText;
    public GameObject recordBadge;
    public GameObject scoresPanel;

    TMP_Text walletText;
    RectTransform revivePanel;
    Button reviveButton;
    TMP_Text reviveLabel;
    TMP_Text reviveBalance;
    readonly List<GameObject> hiddenDuringOffer = new List<GameObject>();

    int reviveCost;

    void OnEnable() => Coin_Counter.WalletChanged += RefreshWallet;
    void OnDisable() => Coin_Counter.WalletChanged -= RefreshWallet;

    void RefreshWallet()
    {
        int balance = Coin_Counter.WalletBalance;
        if (walletText != null) walletText.text = "WALLET: " + balance;
        if (reviveBalance == null) return;
        reviveBalance.text = "WALLET: " + balance;
        reviveButton.interactable = balance >= reviveCost;
        if (balance < reviveCost) reviveBalance.text += "\nNEED " + (reviveCost - balance) + " MORE COINS";
    }

    public void ShowRevive(int cost, UnityAction buy, UnityAction finish)
    {
        if (revivePanel == null)
        {
            revivePanel = new GameObject("Revive offer", typeof(RectTransform)).GetComponent<RectTransform>();
            revivePanel.SetParent(transform, false);
            revivePanel.anchorMin = Vector2.zero;
            revivePanel.anchorMax = Vector2.one;
            revivePanel.offsetMin = revivePanel.offsetMax = Vector2.zero;

            var title = Instantiate(transform.Find("Title").GetComponent<TMP_Text>(), revivePanel);
            title.text = "CONTINUE?";
            title.fontSize = 112f;
            title.rectTransform.anchoredPosition = new Vector2(0f, 280f);
            reviveBalance = Instantiate(bestText, revivePanel);
            reviveButton = OfferButton("Restart Button", -80f, buy);
            reviveLabel = reviveButton.GetComponentInChildren<TMP_Text>(true);
            reviveLabel.fontSize = 56f;
            var endButton = OfferButton("ChangeName Button", -260f, finish);
            endButton.GetComponentInChildren<TMP_Text>(true).text = "END RUN";
        }

        foreach (Transform child in transform)
        {
            if (child == revivePanel || child.name == "Card" || !child.gameObject.activeSelf) continue;
            hiddenDuringOffer.Add(child.gameObject);
            child.gameObject.SetActive(false);
        }
        reviveCost = cost;
        reviveLabel.text = "REVIVE: " + cost;
        RefreshWallet();
        reviveBalance.enableAutoSizing = true;
        reviveBalance.fontSizeMin = 30f;
        reviveBalance.fontSizeMax = 48f;
        reviveBalance.rectTransform.sizeDelta = new Vector2(720f, 145f);
        revivePanel.gameObject.SetActive(true);
    }

    Button OfferButton(string templateName, float y, UnityAction action)
    {
        var button = Instantiate(transform.Find(templateName).GetComponent<Button>(), revivePanel);
        ((RectTransform)button.transform).anchoredPosition = new Vector2(0f, y);
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        return button;
    }

    public void HideRevive()
    {
        revivePanel.gameObject.SetActive(false);
        foreach (var child in hiddenDuringOffer) child.SetActive(true);
        hiddenDuringOffer.Clear();
    }

    static readonly string[] modeNames = { "EASY", "MEDIUM", "HARD", "TAHMA!!" };

    public void Show(string player, int score, bool record, GameDifficulty.Level level)
    {
        nameText.text = PersianText.Fix(player);
        scoreText.enableAutoSizing = true;
        scoreText.fontSizeMin = 48f;
        scoreText.fontSizeMax = 160f;
        scoreText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        scoreText.text = score + "  <size=35%><color=#336B48>+" + Coin_Counter.WalletEarned + " WALLET</color></size>";
        recordBadge.SetActive(record);

        var top = ScoreBoard.Top(level, 1);
        bestText.text = top.Count > 0
            ? "BEST (" + modeNames[(int)level] + "):  " + PersianText.Fix(top[0].name) + "  " + top[0].score
            : "";

        if (walletText == null)
        {
            walletText = Instantiate(bestText, bestText.transform.parent);
            walletText.name = "Wallet Summary";
            var footer = walletText.rectTransform;
            footer.anchorMin = footer.anchorMax = footer.pivot = new Vector2(0.5f, 0f);
            footer.sizeDelta = new Vector2(860f, 66f);
            footer.anchoredPosition = new Vector2(0f, 16f);
            walletText.color = Color.white;
            if (scoresPanel != null && scoresPanel.transform.parent == footer.parent)
                footer.SetSiblingIndex(scoresPanel.transform.GetSiblingIndex());
            walletText.fontSize = 54f;
            walletText.raycastTarget = false;
        }
        walletText.text = "WALLET: " + Coin_Counter.WalletBalance;

        if (scoresPanel != null) scoresPanel.SetActive(false);
    }
}
