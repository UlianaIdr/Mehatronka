using UnityEngine;

public class RaceFinishTrigger : MonoBehaviour
{
    [Header("Машина игрока")]
    [SerializeField] private Transform playerCar;

    [Header("Диагностика")]
    [SerializeField] private bool showDebugLogs = true;

    private void Awake()
    {
        if (playerCar == null)
        {
            Debug.LogError(
                "RaceFinishTrigger: назначь машину в поле Player Car!",
                this
            );
        }

        Collider triggerCollider = GetComponent<Collider>();

        if (triggerCollider == null)
        {
            Debug.LogError(
                "RaceFinishTrigger: на финише нет Collider!",
                this
            );
        }
        else if (!triggerCollider.isTrigger)
        {
            Debug.LogError(
                "RaceFinishTrigger: включи Is Trigger!",
                this
            );
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"Финиш: обнаружен объект {other.name}", this);

        if (playerCar == null)
        {
            Debug.LogError("Player Car не назначен!", this);
            return;
        }

        Transform hitTransform = other.transform;

        bool isPlayerCar =
            hitTransform == playerCar ||
            hitTransform.IsChildOf(playerCar);

        Debug.Log(
            $"Совпадение с машиной: {isPlayerCar}. " +
            $"Обнаружен: {hitTransform.name}, " +
            $"Назначен: {playerCar.name}"
        );

        if (!isPlayerCar)
            return;

        if (RaceManager.Instance == null)
        {
            Debug.LogError("RaceManager.Instance не найден!", this);
            return;
        }

        Debug.Log(
            $"До финиша: raceStarted = {RaceManager.Instance.raceStarted}, " +
            $"raceFinished = {RaceManager.Instance.raceFinished}"
        );

        RaceManager.Instance.FinishRace();

        Debug.Log(
            $"После финиша: raceStarted = {RaceManager.Instance.raceStarted}, " +
            $"raceFinished = {RaceManager.Instance.raceFinished}"
        );
    }
}