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
    [SerializeField] private GameObject sleepPanel;
    [SerializeField] private float explorationTime = 60f;
    [SerializeField] private float returnDelay = 2f;

    private string currentScene = "";
    private bool isExploring;
    private bool isSleeping;
    private float sleepTimer;
    private float returnTimer;
    private MicrogameTimer microgameTimer;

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
        LoadMinigame(sceneName);
        SetVignette(0f);
        vignetteImage.gameObject.SetActive(true);
    }

    void LoadMinigame(string sceneName)
    {
        currentScene = sceneName;
        GameData.minigameFinished = false;
        returnTimer = 0f;
        microgameTimer = null;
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
            microgameTimer = FindAnyObjectByType<MicrogameTimer>();

        if (microgameTimer != null)
            timerText.text = Mathf.CeilToInt(microgameTimer.GetTimeRemaining()).ToString();

        if (GameData.minigameFinished)
        {
            returnTimer += Time.deltaTime;
            if (returnTimer >= returnDelay)
                EndMinigame();
        }
    }

    void UpdateExploration()
    {
        if (isSleeping) return;

        sleepTimer -= Time.deltaTime;
        SetVignette(1f - sleepTimer / explorationTime);

        if (sleepTimer <= 0f)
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

    void SetVignette(float alpha)
    {
        Color color = vignetteImage.color;
        color.a = alpha;
        vignetteImage.color = color;
    }

    void HideMinigameUI()
    {
        timerText.gameObject.SetActive(false);
        vignetteImage.gameObject.SetActive(false);
        sleepPanel.SetActive(false);
    }
}
