using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class LoserMenu : MonoBehaviour
{
    public static bool GameIsPaused = false;

    public GameObject pauseMenuUI;
    public GameObject Player;
    public GameOverView view;   // the comic GAME OVER card

    private bool shown = false;
    static readonly int[] reviveCosts = { 200, 500, 1000 };
    int revivesUsed;
    bool offeringRevive;
    bool recordThisRun;

    void Update()
    {
        if (!shown && Player.activeSelf == false)
        {
            Pause();
        }
        // Phone back key on the GAME OVER screen goes back to the menu
        else if (shown && Input.GetKeyDown(KeyCode.Escape))
        {
            if (offeringRevive) FinishRun();
            else GoToMenu();
        }
    }

    public void Resume()
    {
        pauseMenuUI.SetActive(false);
        Player.SetActive(true);
        Coin_Counter.coins = 0;
        Time.timeScale = 1f;
        GameIsPaused = false;
        shown = false;
    }

    void Pause()
    {
        shown = true;
        // Save before the revive prompt: the browser can close while it is open.
        recordThisRun |= ScoreBoard.Submit(NamePopup.CurrentName, GameDifficulty.Current, Coin_Counter.coins);
        Sfx.Play("lose", 0.9f, 0f);
        Haptics.Buzz();   // vibrate (can be turned off in OPTIONS)
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        GameIsPaused = true;
        if (view != null && revivesUsed < reviveCosts.Length)
        {
            offeringRevive = true;
            view.ShowRevive(reviveCosts[revivesUsed], TryRevive, FinishRun);
        }
        else ShowFinalScore();
    }

    void TryRevive()
    {
        if (!offeringRevive) return;
        int cost = reviveCosts[revivesUsed];
        if (Coin_Counter.WalletBalance < cost) return;

        offeringRevive = false;
        revivesUsed++;
        Coin_Counter.WalletBalance -= cost;
        PlayerPrefs.Save();

        view.HideRevive();
        pauseMenuUI.SetActive(false);
        Player.SetActive(true);
        var shield = Player.GetComponent<PlayerShield>();
        if (shield == null) shield = Player.AddComponent<PlayerShield>();
        shield.Activate(2f);
        shown = false;
        GameIsPaused = false;
        Time.timeScale = 1f;
    }

    void FinishRun()
    {
        if (!offeringRevive) return;
        offeringRevive = false;
        view.HideRevive();
        ShowFinalScore();
    }

    // The result was already checkpointed when the player lost.
    void ShowFinalScore()
    {
        int score = Coin_Counter.coins;
        string player = NamePopup.CurrentName;

        if (view != null)
        {
            view.Show(player, score, recordThisRun, GameDifficulty.Current);
        }
        else
        {
            Transform t = pauseMenuUI.transform.Find("MainLoserMenu/ShowScore Text");
            TMP_Text text = t != null ? t.GetComponent<TMP_Text>() : null;
            if (text != null)
            {
                text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                text.text = "YOUR SCORE\n<size=150%>" + score + "</size>"
                    + (recordThisRun ? "\n<size=70%><color=#FFD600>NEW RECORD!</color></size>" : "");
            }
        }

        Coin_Counter counter = FindFirstObjectByType<Coin_Counter>();
        if (counter != null) counter.gameObject.SetActive(false);
    }

    // Lets the next person type their name: back to the menu with the name window open.
    public void ChangeName()
    {
        Resume();
        NamePopup.openOnLoad = true;
        SceneManager.LoadScene(0);
    }

    public void GoToMenu()
    {
        Resume();
        SceneManager.LoadScene(0);
    }

    public void Restart()
    {
        Resume();
        SceneManager.LoadScene(1);
    }
}
