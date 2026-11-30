using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MinigameLink : MonoBehaviour
{
    [SerializeField] private StoryManager storyManager;
    [SerializeField] private GameObject[] storyObjects;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Image vignetteImage;
    [SerializeField] private Image blackImage;
    [SerializeField] private GameObject sleepPanel;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private float explorationTime = 60f;
    [SerializeField] private float blackFadeTime = 2f;
    [SerializeField] private float returnDelay = 2f;

    private string currentScene = "";
    private bool isExploring;
    private bool isSleeping;
    private bool explorationWon;
    private float sleepTimer;
    private float blackTimer;
    private float returnTimer;
    private MicrogameTimer microgameTimer;
    private bool puzzleStarted;
    private float puzzleStartTime;

    void Start()
    {
        HideMinigameUI();
    }

    public void StartPuzzle(string sceneName)
    {
        isExploring = false;
        LoadMinigame(sceneName);
        timerText.gameObject.SetActive(true);
    }

    public void StartExploration(string sceneName)
    {
        isExploring = true;
        isSleeping = false;
        sleepTimer = explorationTime;
        blackTimer = 0f;
        explorationWon = false;
        LoadMinigame(sceneName);
        SetAlpha(vignetteImage, 0f);
        SetAlpha(blackImage, 0f);
        vignetteImage.gameObject.SetActive(true);
        blackImage.gameObject.SetActive(true);
    }

    void LoadMinigame(string sceneName)
    {
        currentScene = sceneName;
        GameData.minigameFinished = false;
        returnTimer = 0f;
        microgameTimer = null;
        puzzleStarted = false;
        SetStoryVisible(false);
        SceneManager.LoadScene(sceneName, LoadSceneMode.Additive);
    }

    void Update()
    {
        if (currentScene == "") return;

        if (isExploring)
            UpdateExploration();
        else
            UpdatePuzzle();
    }

    void UpdatePuzzle()
    {
        if (microgameTimer == null)
        {
            microgameTimer = FindAnyObjectByType<MicrogameTimer>();
            if (microgameTimer != null)
                puzzleStartTime = microgameTimer.GetTimeRemaining();
        }

        if (microgameTimer != null)
        {
            timerText.text = Mathf.CeilToInt(microgameTimer.GetTimeRemaining()).ToString();

            if (!puzzleStarted)
            {
                if (microgameTimer.GetTimeRemaining() < puzzleStartTime)
                    puzzleStarted = true;

                SetPiecesEnabled(puzzleStarted);
            }
        }

        if (GameData.minigameFinished)
        {
            returnTimer += Time.deltaTime;
            if (returnTimer >= returnDelay)
                EndMinigame();
        }
    }

    void SetPiecesEnabled(bool enabled)
    {
        ItemDragger[] pieces = FindObjectsByType<ItemDragger>(FindObjectsSortMode.None);
        for (int i = 0; i < pieces.Length; i++)
        {
            Collider2D pieceCollider = pieces[i].GetComponent<Collider2D>();
            if (pieceCollider != null)
                pieceCollider.enabled = enabled;
        }
    }

    void UpdateExploration()
    {
        if (isSleeping || explorationWon) return;

        if (sleepTimer > 0f)
        {
            sleepTimer -= Time.deltaTime;
            SetAlpha(vignetteImage, 1f - sleepTimer / explorationTime);
            return;
        }

        blackTimer += Time.deltaTime;
        SetAlpha(blackImage, blackTimer / blackFadeTime);

        if (blackTimer >= blackFadeTime)
        {
            isSleeping = true;
            sleepPanel.SetActive(true);
        }
    }

    public void EndMinigame()
    {
        ItemDragger[] pieces = FindObjectsByType<ItemDragger>(FindObjectsSortMode.None);
        for (int i = 0; i < pieces.Length; i++)
            Destroy(pieces[i].gameObject);

        SceneManager.UnloadSceneAsync(currentScene);
        currentScene = "";
        HideMinigameUI();
        SetStoryVisible(true);
        storyManager.ContinueStory();
    }

    void SetStoryVisible(bool visible)
    {
        for (int i = 0; i < storyObjects.Length; i++)
            storyObjects[i].SetActive(visible);
    }

    void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    void HideMinigameUI()
    {
        timerText.gameObject.SetActive(false);
        vignetteImage.gameObject.SetActive(false);
        blackImage.gameObject.SetActive(false);
        sleepPanel.SetActive(false);
        winPanel.SetActive(false);
    }

    public void WinExploration()
    {
        if (!isExploring || isSleeping || explorationWon) return;
        explorationWon = true;
        winPanel.SetActive(true);
    }
}
