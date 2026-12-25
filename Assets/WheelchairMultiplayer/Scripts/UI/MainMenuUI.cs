using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject joinPanel;

    [SerializeField] private Button hostButton;
    [SerializeField] private Button clientButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [SerializeField] private Button settingsBackButton;
    [SerializeField] private Button joinBackButton;

    void Start()
    {
        ShowMain();

        hostButton.onClick.AddListener(OnHost);
        clientButton.onClick.AddListener(() => Show(joinPanel));
        settingsButton.onClick.AddListener(() => Show(settingsPanel));
        quitButton.onClick.AddListener(() => Application.Quit());

        settingsBackButton.onClick.AddListener(ShowMain);
        joinBackButton.onClick.AddListener(ShowMain);
    }

    void ShowMain()
    {
        Show(mainPanel);
    }

    void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        joinPanel.SetActive(panel == joinPanel);
    }

    void OnHost()
    {
        if (!NetworkManager.Singleton.StartHost())
        {
            Debug.LogError("Не удалось запустить хост");
            return;
        }
        NetworkManager.Singleton.SceneManager.LoadScene("Lobby", LoadSceneMode.Single);
    }
}