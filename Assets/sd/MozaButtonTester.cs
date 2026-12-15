using UnityEngine;
using System.Collections.Generic;

public class MozaButtonTester : MonoBehaviour
{
    [Header("Display")]
    [SerializeField] private bool showOnStart = true;
    [SerializeField] private int fontSize = 26;

    private bool showDisplay;
    private string lastButton = "None";

    private List<string> buttonHistory =
        new List<string>();

    private GUIStyle textStyle;

    private void Start()
    {
        showDisplay = showOnStart;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F4))
        {
            showDisplay = !showDisplay;
        }

        if (Input.GetKeyDown(KeyCode.F5))
        {
            buttonHistory.Clear();
            lastButton = "None";
        }

        for (int i = 0; i < 20; i++)
        {
            KeyCode key = (KeyCode)(
                (int)KeyCode.JoystickButton0 + i
            );

            if (Input.GetKeyDown(key))
            {
                lastButton = "JoystickButton" + i;

                buttonHistory.Insert(0, lastButton);

                if (buttonHistory.Count > 6)
                {
                    buttonHistory.RemoveAt(
                        buttonHistory.Count - 1
                    );
                }
            }
        }
    }

    private void OnGUI()
    {
        if (!showDisplay)
            return;

        if (textStyle == null)
        {
            textStyle = new GUIStyle(GUI.skin.label);
            textStyle.fontSize = fontSize;
            textStyle.normal.textColor = Color.white;
        }

        GUILayout.BeginArea(
            new Rect(20, 20, 450, 400),
            GUI.skin.box
        );

        GUILayout.Label(
            "MOZA BUTTON TESTER",
            textStyle
        );

        GUILayout.Space(10);

        GUILayout.Label(
            "Last button: " + lastButton,
            textStyle
        );

        GUILayout.Space(10);

        GUILayout.Label("Button history:", textStyle);

        foreach (string button in buttonHistory)
        {
            GUILayout.Label(button, textStyle);
        }

        GUILayout.Space(10);

        GUILayout.Label("F4 - Hide / Show", textStyle);
        GUILayout.Label("F5 - Clear history", textStyle);

        GUILayout.EndArea();
    }
}