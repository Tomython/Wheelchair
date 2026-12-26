using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject joinPanel;

    [Header("Main panel")]
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button clientButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Join panel")]
    [SerializeField] private TMP_InputField joinCodeInput;
    [SerializeField] private Button joinButton;
    [SerializeField] private Button joinBackButton;

    [Header("Settings panel")]
    [SerializeField] private Button settingsBackButton;

    [Header("Error display (опционально)")]
    [SerializeField] private TMP_Text errorText;

    void Awake()
    {
        SettingsManager.Load();
    }

    void Start()
    {
        ShowMain();

        newGameButton.onClick.AddListener(OnNewGame);
        continueButton.onClick.AddListener(OnContinue);
        clientButton.onClick.AddListener(() => Show(joinPanel));
        settingsButton.onClick.AddListener(() => Show(settingsPanel));
        quitButton.onClick.AddListener(() => Application.Quit());

        joinButton.onClick.AddListener(OnJoin);
        joinBackButton.onClick.AddListener(ShowMain);
        settingsBackButton.onClick.AddListener(ShowMain);

        continueButton.interactable = GameState.HasSave();

        if (errorText != null) errorText.text = "";
    }

    void ShowMain() => Show(mainPanel);

    void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        joinPanel.SetActive(panel == joinPanel);
    }

    void ShowError(string msg)
    {
        if (errorText != null) errorText.text = msg;
        Debug.LogError(msg);
    }

    async void OnNewGame()
    {
        GameState.DeleteSave();
        await StartHostAndGoLobby();
    }

    async void OnContinue()
    {
        await StartHostAndGoLobby();
    }

    async Task StartHostAndGoLobby()
    {
        try
        {
            RelayManager.Reset();
            string code = await RelayManager.StartHostWithRelay(4);
            Debug.Log($"Лобби создано, код: {code}");

            NetworkManager.Singleton.SceneManager.LoadScene("Lobby", LoadSceneMode.Single);
        }
        catch (System.Exception e)
        {
            ShowError($"Не удалось создать лобби: {e.Message}");
        }
    }

    async void OnJoin()
    {
        string code = (joinCodeInput.text ?? "").Trim().ToUpper();
        if (string.IsNullOrEmpty(code))
        {
            ShowError("Введите код приглашения");
            return;
        }

        try
        {
            await RelayManager.StartClientWithRelay(code);
        }
        catch (System.Exception e)
        {
            ShowError($"Не удалось подключиться: {e.Message}");
        }
    }
}