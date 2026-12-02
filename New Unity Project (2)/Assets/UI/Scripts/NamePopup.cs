using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Player name editor for settings and the game-over shortcut.
// Accepts Persian letters, English letters (always capital), numbers and spaces.
// PC: type with the keyboard. Phone: tap the box to open the phone keyboard.
public class NamePopup : MonoBehaviour
{
    public const string PrefKey = "PlayerName";
    public const int MaxLength = 10;

    // Set by the lose screen's CHANGE NAME button so the window opens when the menu loads.
    public static bool openOnLoad = false;

    public RectTransform card;
    public TMP_Text display;      // shows the name (Persian joined, right-to-left)
    public GameObject placeholder;

    string value = "";
    TouchScreenKeyboard keyboard;
    Vector2 cardCenter;

    void Awake()
    {
        cardCenter = card.anchoredPosition;
        var go = (RectTransform)card.Find("Go Button");
        var back = (RectTransform)transform.Find("Back Button");
        back.SetParent(card, false);
        back.sizeDelta = new Vector2(235f, 94f);
        back.anchoredPosition = new Vector2(-206f, -169f);
        go.sizeDelta = new Vector2(360f, 127f);
        go.anchoredPosition = new Vector2(122f, -169f);
    }

    public static string CurrentName
    {
        get
        {
            string name = PlayerPrefs.GetString(PrefKey, "PLAYER");
            return HasVisibleName(name) ? name : "PLAYER";
        }
    }

    bool fromSettings;

    public void ShowSettings()
    {
        Show();
        fromSettings = true;
        card.Find("Go Button").GetComponentInChildren<TMP_Text>().text = "SAVE";
    }

    public void Show()
    {
        fromSettings = false;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        card.Find("Go Button").GetComponentInChildren<TMP_Text>().text = "GO!";
        value = Clean(CurrentName);
        Refresh();
    }

    public void Hide()
    {
        CloseKeyboard();
        gameObject.SetActive(false);
    }

    // Called when the name box is tapped
    public void OpenKeyboard()
    {
        if (!TouchScreenKeyboard.isSupported) return;
        if (keyboard != null && keyboard.active) return;
        keyboard = TouchScreenKeyboard.Open(value, TouchScreenKeyboardType.Default, false, false, false, false, "", MaxLength);
    }

    void CloseKeyboard()
    {
        if (keyboard != null && keyboard.active) keyboard.active = false;
        keyboard = null;
    }

    void Update()
    {
        if (keyboard != null)
        {
            // phone keyboard
            string typed = Clean(keyboard.text);
            if (typed != value) { value = typed; Refresh(); }
            if (keyboard.status == TouchScreenKeyboard.Status.Done) { keyboard = null; Confirm(); }
            else if (keyboard.status != TouchScreenKeyboard.Status.Visible) keyboard = null;
            return;
        }

        // computer keyboard
        string input = Input.inputString;
        if (string.IsNullOrEmpty(input)) return;
        bool changed = false;
        foreach (char ch in input)
        {
            if (ch == '\b')
            {
                if (value.Length > 0) { value = value.Substring(0, value.Length - 1); changed = true; }
            }
            else if (ch == '\n' || ch == '\r')
            {
                Confirm();
                return;
            }
            else
            {
                char c = Allowed(ch);
                if (c != '\0' && value.Length < MaxLength) { value += c; changed = true; }
            }
        }
        if (changed) Refresh();
    }

    void Refresh()
    {
        display.text = PersianText.Fix(value);
        if (placeholder != null) placeholder.SetActive(!HasVisibleName(value));
    }

    public void Confirm()
    {
        string name = Clean(value).Trim(' ', '\u200c');
        if (!HasVisibleName(name))
        {
            StopAllCoroutines();
            StartCoroutine(Shake());
            return;
        }
        CloseKeyboard();
        PlayerPrefs.SetString(PrefKey, name);
        PlayerPrefs.Save();
        if (fromSettings) Hide();
        else SceneManager.LoadScene(1);
    }

    internal static bool HasVisibleName(string name)
    {
        if (name == null) return false;
        foreach (char c in name)
            if (char.IsLetterOrDigit(c)) return true;
        return false;
    }

    static char Allowed(char c)
    {
        c = PersianText.Normalize(char.ToUpperInvariant(c));
        if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == ' ') return c;
        if (PersianText.IsPersianLetter(c)) return c;
        if (c >= '۰' && c <= '۹') return c;   // Persian digits
        if (c == '‌') return c;                      // half-space (نیم‌فاصله)
        return '\0';
    }

    public static string Clean(string s)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char ch in s ?? "")
        {
            char c = Allowed(ch);
            if (c != '\0' && sb.Length < MaxLength) sb.Append(c);
        }
        return sb.ToString();
    }

    void OnDisable() { card.anchoredPosition = cardCenter; }

    IEnumerator Shake()
    {
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            card.anchoredPosition = cardCenter + new Vector2(Mathf.Sin(t * 70f) * 18f * (1f - t / 0.35f), 0f);
            yield return null;
        }
        card.anchoredPosition = cardCenter;
    }
}
