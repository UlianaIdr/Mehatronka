using UnityEngine;
using UnityEngine.UI;

public class CarSystemDebugDisplay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CarInputManager inputManager;
    [SerializeField] private MotionTelemetryHandler telemetryHandler;

    [Header("Display")]
    [SerializeField] private bool showOnStart = true;
    [SerializeField] private float distanceFromCamera = 1.5f;

    private Canvas canvas;
    private Text debugText;
    private float updateTimer;

    private void Start()
    {
        if (inputManager == null)
            inputManager = FindObjectOfType<CarInputManager>();

        if (telemetryHandler == null)
            telemetryHandler = FindObjectOfType<MotionTelemetryHandler>();

        CreateDisplay();
        canvas.enabled = showOnStart;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F3))
            canvas.enabled = !canvas.enabled;

        if (Time.unscaledTime < updateTimer)
            return;

        updateTimer = Time.unscaledTime + 0.1f;
        UpdateDisplay();
    }

    private void CreateDisplay()
    {
        GameObject canvasObject = new GameObject("Car Debug Canvas");
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = GetComponent<Camera>();
        canvas.sortingOrder = 100;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1000f, 500f);

        canvasObject.transform.localPosition =
            new Vector3(0f, -0.25f, distanceFromCamera);

        canvasObject.transform.localRotation = Quaternion.identity;
        canvasObject.transform.localScale = Vector3.one * 0.0012f;

        GameObject backgroundObject = new GameObject("Background");
        backgroundObject.transform.SetParent(canvasObject.transform, false);

        Image background = backgroundObject.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.75f);

        RectTransform backgroundRect =
            backgroundObject.GetComponent<RectTransform>();

        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        GameObject textObject = new GameObject("Debug Text");
        textObject.transform.SetParent(backgroundObject.transform, false);

        debugText = textObject.AddComponent<Text>();
        debugText.fontSize = 28;
        debugText.color = Color.white;
        debugText.alignment = TextAnchor.UpperLeft;
        debugText.horizontalOverflow = HorizontalWrapMode.Wrap;
        debugText.verticalOverflow = VerticalWrapMode.Overflow;
        debugText.supportRichText = true;

        RectTransform textRect =
            textObject.GetComponent<RectTransform>();

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(25f, 20f);
        textRect.offsetMax = new Vector2(-25f, -20f);
    }

    private void UpdateDisplay()
    {
        if (debugText == null)
            return;

        string inputInfo = inputManager != null
            ? GetInputInfo()
            : "Менеджер управления не найден";

        string telemetryInfo;

        if (telemetryHandler == null)
        {
            telemetryInfo = "Отправитель телеметрии не найден";
        }
        else
        {
            telemetryInfo =
                "Отправка: " +
                (telemetryHandler.IsSending ? "ЗАПУЩЕНА" : "ОСТАНОВЛЕНА") +
                "\n" +
                telemetryHandler.TelemetryData;
        }

        debugText.text =
            inputInfo +
            "\n\nПЛАТФОРМА ДВИЖЕНИЯ (4DOF)\n" +
            telemetryInfo +
            "\n\nF3 — скрыть / показать панель";
    }

    private string GetInputInfo()
    {
        return
            "СИСТЕМА УПРАВЛЕНИЯ\n" +
            "MOZA: " + (inputManager.MozaConnected ? "ПОДКЛЮЧЕНА" : "НЕ ПОДКЛЮЧЕНА") + "\n" +
            "Активное устройство: " + inputManager.ActiveDevice + "\n" +
            "Steering: " + inputManager.Steering.ToString("F2") + "\n" +
            "Throttle: " + inputManager.Throttle.ToString("F2") + "\n" +
            "Назад / тормоз: " + inputManager.Reverse.ToString("F2");
    }
}