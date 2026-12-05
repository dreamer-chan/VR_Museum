using TMPro;
using UnityEngine;

public class VRKeyboard : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputField;
    private bool shift;

    public void SetTarget(TMP_InputField field)
    {
        inputField = field;
        inputField.ActivateInputField();
    }

    public void PressKey(string key)
    {
        if (inputField == null || string.IsNullOrEmpty(key)) return;
        inputField.text += shift ? key.ToUpper() : key.ToLower();
        inputField.caretPosition = inputField.text.Length;
        inputField.ActivateInputField();
    }

    public void Backspace()
    {
        if (inputField == null || inputField.text.Length == 0) return;
        inputField.text = inputField.text.Substring(0, inputField.text.Length - 1);
        inputField.caretPosition = inputField.text.Length;
    }

    public void Space() => PressKey(" ");
    public void ToggleShift() => shift = !shift;
    public void Submit() { /* обработка ввода */ }
}