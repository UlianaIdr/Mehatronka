
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class MozaMenuController : MonoBehaviour
{
    [Header("Menu Buttons")]
    [SerializeField] private Button[] buttons;

    [Header("MOZA Navigation")]
    [SerializeField]
    private KeyCode upButton =
        KeyCode.JoystickButton4;

    [SerializeField]
    private KeyCode downButton =
        KeyCode.JoystickButton6;

    [Header("MOZA Submit")]
    [SerializeField]
    private KeyCode startButton =
        KeyCode.JoystickButton9;

    [SerializeField]
    private KeyCode backupSubmitButton =
        KeyCode.JoystickButton0;

    [Header("Selection Colors")]
    [SerializeField]
    private Color normalColor =
        Color.white;

    [SerializeField]
    private Color selectedColor =
        Color.yellow;

    [Header("Navigation Settings")]
    [SerializeField] private bool loopSelection = true;

    private int selectedIndex = -1;

    private void OnEnable()
    {
        selectedIndex = -1;
        SelectFirstButton();
    }

    private void OnDisable()
    {
        if (buttons == null)
            return;

        foreach (Button button in buttons)
        {
            if (button != null &&
                button.targetGraphic != null)
            {
                button.targetGraphic.CrossFadeColor(
                    normalColor,
                    0f,
                    true,
                    true
                );
            }
        }

        if (EventSystem.current != null &&
            selectedIndex >= 0 &&
            selectedIndex < buttons.Length &&
            buttons[selectedIndex] != null &&
            EventSystem.current.currentSelectedGameObject ==
                buttons[selectedIndex].gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        selectedIndex = -1;
    }

    private void Update()
    {
        if (buttons == null || buttons.Length == 0)
            return;

        if (!IsAvailable(selectedIndex))
            SelectFirstButton();

        if (IsPressed(upButton))
        {
            MoveSelection(-1);
        }
        else if (IsPressed(downButton))
        {
            MoveSelection(1);
        }
        else if (IsPressed(startButton) ||
                 IsPressed(backupSubmitButton))
        {
            PressSelectedButton();
        }
    }

    private bool IsPressed(KeyCode key)
    {
        return key != KeyCode.None &&
               Input.GetKeyDown(key);
    }

    private void SelectFirstButton()
    {
        selectedIndex = -1;

        for (int i = 0; i < buttons.Length; i++)
        {
            if (IsAvailable(i))
            {
                selectedIndex = i;
                break;
            }
        }

        UpdateSelection();
    }

    private void MoveSelection(int direction)
    {
        if (buttons == null || buttons.Length == 0)
            return;

        if (selectedIndex < 0)
        {
            SelectFirstButton();
            return;
        }

        int nextIndex = selectedIndex;

        for (int i = 0; i < buttons.Length; i++)
        {
            nextIndex += direction;

            if (nextIndex < 0)
            {
                if (!loopSelection)
                    return;

                nextIndex = buttons.Length - 1;
            }

            if (nextIndex >= buttons.Length)
            {
                if (!loopSelection)
                    return;

                nextIndex = 0;
            }

            if (IsAvailable(nextIndex))
            {
                selectedIndex = nextIndex;
                UpdateSelection();
                return;
            }
        }
    }

    private bool IsAvailable(int index)
    {
        return buttons != null &&
               index >= 0 &&
               index < buttons.Length &&
               buttons[index] != null &&
               buttons[index].gameObject.activeInHierarchy &&
               buttons[index].IsInteractable();
    }

    private void UpdateSelection()
    {
        if (buttons == null)
            return;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(
                IsAvailable(selectedIndex)
                    ? buttons[selectedIndex].gameObject
                    : null
            );
        }

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];

            if (button == null ||
                button.targetGraphic == null)
            {
                continue;
            }

            Color targetColor;

            if (!button.IsInteractable())
            {
                targetColor = button.colors.disabledColor;
            }
            else
            {
                targetColor = i == selectedIndex
                    ? selectedColor
                    : normalColor;
            }

            button.targetGraphic.CrossFadeColor(
                targetColor,
                0f,
                true,
                true
            );
        }
    }

    private void PressSelectedButton()
    {
        if (!IsAvailable(selectedIndex))
            return;

        buttons[selectedIndex].onClick.Invoke();
    }
}
