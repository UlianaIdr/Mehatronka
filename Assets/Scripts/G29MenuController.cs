using UnityEngine;
using UnityEngine.UI;
using LogitechG29.Sample.Input;

public class G29MenuController : MonoBehaviour
{
    [Header("G29 Input")]
    [SerializeField] private InputControllerReader inputReader;

    [Header("Menu Buttons")]
    [SerializeField] private Button[] menuButtons;

    [Header("Navigation")]
    [SerializeField] private bool useHatSwitch = true;

    private int selectedIndex;
    private bool previousLeftBumper;
    private bool previousRightBumper;
    private bool previousLeftStick;
    private bool previousRightStick;
    private float previousHatY;

    private void OnEnable()
    {
        selectedIndex = 0;
        UpdateSelection();
    }

    private void Update()
    {
        if (inputReader == null || menuButtons == null ||
            menuButtons.Length == 0)
            return;

        bool leftBumper = inputReader.LeftBumper;
        bool rightBumper = inputReader.RightBumper;
        bool leftStick = inputReader.LeftStickButton;
        bool rightStick = inputReader.RightStickButton;

        if (leftBumper && !previousLeftBumper)
            SelectNext();

        if (rightBumper && !previousRightBumper)
            ConfirmSelection();

        if (leftStick && !previousLeftStick)
            SelectPrevious();

        if (rightStick && !previousRightStick)
            SelectNext();

        if (useHatSwitch)
        {
            float hatY = inputReader.HatSwitch.y;

            if (hatY > 0.5f && previousHatY <= 0.5f)
                SelectPrevious();

            if (hatY < -0.5f && previousHatY >= -0.5f)
                SelectNext();

            previousHatY = hatY;
        }

        previousLeftBumper = leftBumper;
        previousRightBumper = rightBumper;
        previousLeftStick = leftStick;
        previousRightStick = rightStick;
    }

    private void SelectNext()
    {
        selectedIndex = (selectedIndex + 1) % menuButtons.Length;
        UpdateSelection();
    }

    private void SelectPrevious()
    {
        selectedIndex--;

        if (selectedIndex < 0)
            selectedIndex = menuButtons.Length - 1;

        UpdateSelection();
    }

    private void ConfirmSelection()
    {
        if (menuButtons[selectedIndex] != null &&
            menuButtons[selectedIndex].interactable)
        {
            menuButtons[selectedIndex].onClick.Invoke();
        }
    }

    private void UpdateSelection()
    {
        for (int i = 0; i < menuButtons.Length; i++)
        {
            if (menuButtons[i] == null)
                continue;

            var colors = menuButtons[i].colors;
            colors.normalColor = i == selectedIndex
                ? Color.yellow
                : Color.white;

            menuButtons[i].colors = colors;
        }
    }
}