using UnityEngine;
using UnityEngine.UI;

public class SettingsUI : MonoBehaviour
{
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private Toggle vsyncToggle;

    void OnEnable()
    {
        // Загружаем текущие значения в UI при каждом открытии панели
        masterSlider.value = SettingsManager.Data.masterVolume;
        musicSlider.value = SettingsManager.Data.musicVolume;
        sfxSlider.value = SettingsManager.Data.sfxVolume;
        sensitivitySlider.value = SettingsManager.Data.mouseSensitivity;
        vsyncToggle.isOn = SettingsManager.Data.vsync;
    }

    void Start()
    {
        masterSlider.onValueChanged.AddListener(v => { SettingsManager.Data.masterVolume = v; SettingsManager.Apply(); SettingsManager.Save(); });
        musicSlider.onValueChanged.AddListener(v => { SettingsManager.Data.musicVolume = v; SettingsManager.Apply(); SettingsManager.Save(); });
        sfxSlider.onValueChanged.AddListener(v => { SettingsManager.Data.sfxVolume = v; SettingsManager.Apply(); SettingsManager.Save(); });
        sensitivitySlider.onValueChanged.AddListener(v => { SettingsManager.Data.mouseSensitivity = v; SettingsManager.Apply(); SettingsManager.Save(); });
        vsyncToggle.onValueChanged.AddListener(v => { SettingsManager.Data.vsync = v; SettingsManager.Apply(); SettingsManager.Save(); });
    }
}