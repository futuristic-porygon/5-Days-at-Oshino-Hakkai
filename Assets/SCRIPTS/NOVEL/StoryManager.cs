using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;
using UnityEngine.UI;

public class StoryManager : MonoBehaviour
{
    [Header("Archivo de texto")]
    [SerializeField] private TextAsset storyFile;
    [SerializeField] private string startBlock = "Llegada";

    [Header("UI - Diálogo")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private GameObject continueIndicator;
    [SerializeField] private float blinkSpeed = 4f;

    [Header("UI - Opciones")]
    [SerializeField] private GameObject choicesPanel;
    [SerializeField] private GameObject[] choiceButtons;
    [SerializeField] private TMP_Text[] choiceTexts;

    [Header("UI - Fondos y Personajes")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image characterImage;

    [Header("UI - Historial y Auto")]
    [SerializeField] private GameObject historyPanel;
    [SerializeField] private TMP_Text historyText;
    [SerializeField] private float autoModeDelay = 2f;

    [Header("Minijuegos")]
    [SerializeField] private MinigameLink minigameLink;

    [Header("Final")]
    [SerializeField] private GameObject endPanel;

    [System.Serializable]
    public struct SpriteMapping { public string id; public Sprite sprite; }

    [Header("Diccionarios de Sprites")]
    [SerializeField] private SpriteMapping[] backgrounds;
    [SerializeField] private SpriteMapping[] characters;

    private Dictionary<string, Sprite> bgDict = new Dictionary<string, Sprite>();
    private Dictionary<string, Sprite> charDict = new Dictionary<string, Sprite>();

    private string[] lines;
    private int currentLine;
    private bool waitingChoice;
    private bool isShowingAffection = false;

    private CanvasGroup indicatorCanvasGroup;
    private float blinkTimer;

    private Vector2 originalCharPos;
    private Coroutine shakeCoroutine;

    private List<string> dialogueHistory = new List<string>();
    private bool isAutoMode = false;
    private bool isHistoryOpen = false;
    private float autoTimer = 0f;
    private bool isInMinigame = false;

    void Start()
    {
        if (storyFile != null)
            lines = storyFile.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        else
            Debug.LogError("¡Falta asignar el TextAsset en el Inspector!");

        foreach (var b in backgrounds) bgDict[b.id] = b.sprite;
        foreach (var c in characters) charDict[c.id] = c.sprite;

        choicesPanel.SetActive(false);
        if (historyPanel != null) historyPanel.SetActive(false);

        if (continueIndicator != null)
        {
            indicatorCanvasGroup = continueIndicator.GetComponent<CanvasGroup>();
            if (indicatorCanvasGroup == null)
                indicatorCanvasGroup = continueIndicator.AddComponent<CanvasGroup>();
            continueIndicator.SetActive(false);
        }

        if (characterImage != null)
            originalCharPos = characterImage.rectTransform.anchoredPosition;

        if (endPanel != null) endPanel.SetActive(false);

        GoToBlock(startBlock);
    }

    void Update()
    {
        UpdateContinueIndicator();
        if (waitingChoice || isShowingAffection || isHistoryOpen || isInMinigame) return;

        // Manejo del Auto-Modo
        if (isAutoMode)
        {
            autoTimer += Time.deltaTime;
            if (autoTimer >= autoModeDelay)
            {
                autoTimer = 0f;
                NextLine();
            }
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !IsPointerOverUI())
        {
            autoTimer = 0f;
            NextLine();
        }
        else if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
        {
            autoTimer = 0f;
            NextLine();
        }
    }

    // Botón de Auto
    public void ToggleAutoMode()
    {
        isAutoMode = !isAutoMode;
        autoTimer = 0f;
    }

    // Botón de Historial
    public void ToggleHistory()
    {
        isHistoryOpen = !isHistoryOpen;
        historyPanel.SetActive(isHistoryOpen);

        if (isHistoryOpen)
        {
            historyText.text = string.Join("\n\n", dialogueHistory);        }
    }

    public void ContinueStory()
    {
        isInMinigame = false;
        NextLine();
    }

    void GoToBlock(string blockName)
    {
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim() == "#" + blockName)
            {
                currentLine = i + 1;
                NextLine();
                return;
            }
        }
        Debug.LogError("No se encontró el bloque: " + blockName);
        EndDialogue();
    }

    public void NextLine()
    {
        if (waitingChoice || isShowingAffection || isHistoryOpen || isInMinigame) return;

        while (currentLine < lines.Length)
        {
            string line = lines[currentLine].Trim();
            currentLine++;

            if (line == "") continue;

            if (line.StartsWith("@"))
            {
                ProcessSpriteCommand(line);
                continue;
            }

            if (line.StartsWith("!MINIJUEGO"))
            {
                isInMinigame = true;
                minigameLink.StartPuzzle(line.Substring("!MINIJUEGO".Length).Trim());
                return;
            }

            if (line.StartsWith("!EXPLORAR"))
            {
                isInMinigame = true;
                minigameLink.StartExploration(line.Substring("!EXPLORAR".Length).Trim());
                return;
            }

            if (line.StartsWith("?SI"))
            {
                if (line.Contains("|"))
                {
                    string[] conditions = line.Split('|');
                    bool jumped = false;
                    foreach (string cond in conditions)
                    {
                        if (EvaluateCondition(cond.Trim()))
                        {
                            int arrowIndex = cond.IndexOf("->");
                            if (arrowIndex != -1)
                            {
                                string targetBlock = cond.Substring(arrowIndex + 2).Trim();
                                GoToBlock(targetBlock);
                                jumped = true;
                                break;
                            }
                        }
                    }
                    if (jumped) return;
                }
                else
                {
                    if (EvaluateCondition(line))
                    {
                        int arrowIndex = line.IndexOf("->");
                        string targetBlock = line.Substring(arrowIndex + 2).Trim();
                        GoToBlock(targetBlock);
                        return;
                    }
                }
                continue;
            }

            if (line.StartsWith("#")) continue;

            if (line.StartsWith("->"))
            {
                GoToBlock(line.Substring(2).Trim());
                return;
            }
            if (line.StartsWith(">"))
            {
                ShowChoices(currentLine - 1);
                return;
            }

            ShowLine(line);
            return;
        }

        EndDialogue();
    }

    void ProcessSpriteCommand(string line)
    {
        string content = line.Substring(1).Trim();
        string[] parts = content.Split(' ');

        if (parts.Length >= 2)
        {
            string type = parts[0].ToLower();
            string id = parts[1];

            if (type == "personaje" || type == "char")
            {
                if (charDict.TryGetValue(id, out Sprite s))
                {
                    characterImage.sprite = s;
                    characterImage.gameObject.SetActive(true);

                    if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
                    characterImage.rectTransform.anchoredPosition = originalCharPos;

                    if (id.Contains("_enojado") || id.Contains("_enojada"))
                        shakeCoroutine = StartCoroutine(ShakeEffect(0.15f, 10f, 0.3f));
                    else if (id.Contains("_triste"))
                        shakeCoroutine = StartCoroutine(ShakeEffect(0.4f, 5f, 1f));
                    else if (id.Contains("_feliz"))
                        shakeCoroutine = StartCoroutine(JumpEffect(15f, 0.3f));
                }
            }
            else if (type == "fondo" || type == "bg")
            {
                if (bgDict.TryGetValue(id, out Sprite s))
                {
                    backgroundImage.sprite = s;
                }
            }
        }
    }

    private IEnumerator ShakeEffect(float duration, float magnitude, float speed)
    {
        float elapsed = 0.0f;
        while (elapsed < duration)
        {
            float x = (Random.value * 2f - 1f) * magnitude;
            float y = (Random.value * 2f - 1f) * magnitude;
            characterImage.rectTransform.anchoredPosition = originalCharPos + new Vector2(x, y);
            elapsed += Time.deltaTime * speed * 10;
            yield return null;
        }
        characterImage.rectTransform.anchoredPosition = originalCharPos;
    }

    private IEnumerator JumpEffect(float height, float duration)
    {
        float elapsed = 0.0f;
        while (elapsed < duration)
        {
            float y = Mathf.Sin((elapsed / duration) * Mathf.PI) * height;
            characterImage.rectTransform.anchoredPosition = originalCharPos + new Vector2(0, y);
            elapsed += Time.deltaTime;
            yield return null;
        }
        characterImage.rectTransform.anchoredPosition = originalCharPos;
    }

    void ShowLine(string line)
    {
        line = line.Replace("{nombre}", GameData.PlayerName);
        int colonIndex = line.IndexOf(':');
        string currentSpeaker = "";
        string currentText = line;

        if (colonIndex != -1)
        {
            currentSpeaker = line.Substring(0, colonIndex).Trim();
            currentText = line.Substring(colonIndex + 1).Trim();
            speakerText.text = currentSpeaker;
            dialogueText.text = currentText;
        }
        else
        {
            speakerText.text = "";
            dialogueText.text = currentText;
        }

        // Guardar en Historial
        string historyEntry = string.IsNullOrEmpty(currentSpeaker) ? currentText : $"<b>{currentSpeaker}:</b> {currentText}";
        dialogueHistory.Add(historyEntry);

        dialoguePanel.SetActive(true);
        choicesPanel.SetActive(false);
        SetContinueIndicatorActive(true);

        autoTimer = 0f; // Reiniciar timer de auto
    }

    void ShowChoices(int firstLineIndex)
    {
        waitingChoice = true;
        choicesPanel.SetActive(true);
        SetContinueIndicatorActive(false);

        for (int i = 0; i < choiceButtons.Length; i++)
        {
            int lineIndex = firstLineIndex + i;

            if (lineIndex < lines.Length && lines[lineIndex].Trim().StartsWith(">"))
            {
                string[] parts = lines[lineIndex].Trim().Split('|');
                choiceTexts[i].text = parts[0].Trim().Substring(1).Trim();
                choiceButtons[i].SetActive(true);
            }
            else
            {
                choiceButtons[i].SetActive(false);
            }
        }
    }

    public void ChooseOption(int index)
    {
        if (!waitingChoice) return;

        int choiceLineIndex = -1;
        int foundChoices = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim().StartsWith(">"))
            {
                if (foundChoices == index)
                {
                    choiceLineIndex = i;
                    break;
                }
                foundChoices++;
            }
        }

        if (choiceLineIndex == -1) return;

        string[] parts = lines[choiceLineIndex].Trim().Split('|');
        string affectionChange = parts.Length > 1 ? parts[1].Trim() : "";
        if (parts.Length > 2) GameData.SetFlag(parts[2].Trim());

        // Guardar opción elegida en historial
        string optionText = parts[0].Trim().Substring(1).Trim();
        dialogueHistory.Add($"<color=#AAAAAA><i>Opción elegida: {optionText}</i></color>");

        choicesPanel.SetActive(false);
        waitingChoice = false;

        if (!string.IsNullOrEmpty(affectionChange))
        {
            StartCoroutine(ShowAffectionAndContinue(affectionChange, parts.Length > 3 ? parts[3].Trim() : "", choiceLineIndex));
            return;
        }

        if (parts.Length > 3 && parts[3].Trim().StartsWith("->"))
            GoToBlock(parts[3].Trim().Substring(2).Trim());
        else
        {
            currentLine = choiceLineIndex + 1;
            while (currentLine < lines.Length && lines[currentLine].Trim().StartsWith(">"))
                currentLine++;
            NextLine();
        }
    }

    private IEnumerator ShowAffectionAndContinue(string affectionChange, string jumpPart, int choiceLineIndex)
    {
        isShowingAffection = true;

        GameData.AddAffection(affectionChange);

        string name = affectionChange.Split(' ')[0].Replace("afecto_", "");
        string amount = affectionChange.Split(' ')[1];
        string sign = amount.StartsWith("+") ? "subió" : "bajó";
        amount = amount.Replace("+", "").Replace("-", "");

        speakerText.text = "Sistema";
        dialogueText.text = $"<color=#FFD700>Afecto de {name} {sign} {amount} puntos!</color>";

        // Guardar en historial
        dialogueHistory.Add($"<color=#FFD700>Afecto de {name} {sign} {amount} puntos!</color>");

        dialoguePanel.SetActive(true);
        SetContinueIndicatorActive(false);

        yield return new WaitForSeconds(1.5f);

        isShowingAffection = false;

        if (!string.IsNullOrEmpty(jumpPart) && jumpPart.StartsWith("->"))
            GoToBlock(jumpPart.Substring(2).Trim());
        else
        {
            currentLine = choiceLineIndex + 1;
            while (currentLine < lines.Length && lines[currentLine].Trim().StartsWith(">"))
                currentLine++;
            NextLine();
        }
    }

    bool EvaluateCondition(string condition)
    {
        condition = condition.Replace("?SI", "").Trim();
        string[] parts = condition.Split(' ');
        if (parts.Length < 3) return false;

        string varName = parts[0].Trim();
        string op = parts[1].Trim();
        int targetValue = int.Parse(parts[2].Trim());

        int currentValue = 0;
        if (varName == "afecto_hana") currentValue = GameData.afecto_hana;
        else if (varName == "afecto_ruka") currentValue = GameData.afecto_ruka;

        switch (op)
        {
            case ">=": return currentValue >= targetValue;
            case "<=": return currentValue <= targetValue;
            case ">": return currentValue > targetValue;
            case "<": return currentValue < targetValue;
            case "==": return currentValue == targetValue;
            default: return false;
        }
    }

    void EndDialogue()
    {
        dialoguePanel.SetActive(false);
        choicesPanel.SetActive(false);
        SetContinueIndicatorActive(false);
        if (endPanel != null) endPanel.SetActive(true);
    }

    void SetContinueIndicatorActive(bool active)
    {
        if (continueIndicator == null) return;
        continueIndicator.SetActive(active);
        if (active)
        {
            blinkTimer = 0f;
            if (indicatorCanvasGroup != null) indicatorCanvasGroup.alpha = 1f;
        }
    }

    void UpdateContinueIndicator()
    {
        if (continueIndicator == null || !continueIndicator.activeSelf || indicatorCanvasGroup == null) return;
        blinkTimer += Time.deltaTime * blinkSpeed;
        indicatorCanvasGroup.alpha = Mathf.Lerp(0.2f, 1f, (Mathf.Sin(blinkTimer) + 1f) * 0.5f);
    }

    bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;
        if (isHistoryOpen) return true;

        return EventSystem.current.IsPointerOverGameObject();
    }
}