using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameSettingsMenu : MonoBehaviour
{
    [Header("Odwołania")]
    public DeerGaitController deerGaitController; // Twój nowy skrypt na VR playyer
    public Slider volumeSlider;
    public TMP_Dropdown movementDropdown;

    void Start()
    {
        float savedVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        AudioListener.volume = savedVolume;

        if (volumeSlider != null)
        {
            volumeSlider.value = savedVolume;
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (movementDropdown != null)
        {
            // Ustawiamy domyślnie opcję 1 (Chód jelenia)
            movementDropdown.value = 1;
            movementDropdown.onValueChanged.AddListener(OnMovementChanged);
        }
    }

    public void SetVolume(float val)
    {
        AudioListener.volume = val;
        PlayerPrefs.SetFloat("MasterVolume", val);
    }

    public void OnMovementChanged(int index)
    {
        if (deerGaitController == null) return;

        if (index == 0)
        {
            // Płynny chód
            deerGaitController.SetMovementMode(0);
        }
        else
        {
            // Zarówno opcja 1 (Chód jelenia) jak i 2 (Teleportacja - wkrótce) uruchamiają chód jelenia
            deerGaitController.SetMovementMode(1);
        }
    }
}