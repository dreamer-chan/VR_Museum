using UnityEngine;

public class UIToggleObject : MonoBehaviour
{
    [Header("Объект, который нужно включать/выключать")]
    [SerializeField] private GameObject targetObject;

    [Header("Начальное состояние")]
    [SerializeField] private bool isActive = false;

    private void Awake()
    {
        ApplyState();
    }

    // Назначьте этот метод на OnClick() UI-кнопки
    public void Toggle()
    {
        isActive = !isActive;
        ApplyState();
    }

    // Опционально: задать состояние напрямую
    public void SetState(bool value)
    {
        isActive = value;
        ApplyState();
    }

    private void ApplyState()
    {
        if (targetObject == null)
        {
            Debug.LogWarning("TargetObject не назначен.", this);
            return;
        }

        targetObject.SetActive(isActive);
    }
}