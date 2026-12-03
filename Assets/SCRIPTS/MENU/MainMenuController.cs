using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] GameObject panelDim;
    [SerializeField] GameObject[] panels;
    [SerializeField] TMP_InputField nameInput;

    void Start()
    {
        CloseAllPanels();
    }

    public void OpenPanel(GameObject panel)
    {
        CloseAllPanels();
        panelDim.SetActive(true);
        panel.SetActive(true);
    }

    public void CloseAllPanels()
    {
        panelDim.SetActive(false);
        for (int i = 0; i < panels.Length; i++)
            panels[i].SetActive(false);
    }

    public void StartNewGame()
    {
        string name = nameInput.text.Trim();
        if (name == "") return;

        GameData.PlayerName = name;
        SceneManager.LoadScene("EVs");
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
