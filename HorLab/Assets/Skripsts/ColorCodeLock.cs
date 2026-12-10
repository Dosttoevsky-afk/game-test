
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class ColorCodeLock : MonoBehaviour
{
    [Header("Дверь")]
    public DoorScript.SlidingKeyDoor targetDoor;

    [Header("Интерфейс")]
    public GameObject lockPanel;

    [Header("Управление игроком")]
    public MonoBehaviour playerController;

    [Header("Цветовые кнопки")]
    public Button blueButton;
    public Button yellowButton;
    public Button redButton;
    public Button greenButton;

    [Header("Кнопки управления")]
    public Button checkButton;
    public Button resetButton;

    [Header("Слоты выбранных цветов")]
    public Image[] slots;

    [Header("Текст результата")]
    public TMP_Text statusText;

    private List<string> enteredCode = new List<string>();

    private string[] correctCode =
    {
        "Blue",
        "Yellow",
        "Red",
        "Green"
    };

    public bool IsOpen { get; private set; }

    private void Start()
    {
        if (lockPanel == null)
            lockPanel = gameObject;

        blueButton.onClick.AddListener(() => AddColor("Blue", Color.blue));
        yellowButton.onClick.AddListener(() => AddColor("Yellow", Color.yellow));
        redButton.onClick.AddListener(() => AddColor("Red", Color.red));
        greenButton.onClick.AddListener(() => AddColor("Green", Color.green));

        checkButton.onClick.AddListener(CheckCode);
        resetButton.onClick.AddListener(ResetCode);

        ResetCode();

        lockPanel.SetActive(false);
    }

    public void OpenLock()
    {
        if (targetDoor == null)
        {
            Debug.LogError("В ColorCodeLock не назначена дверь!");
            return;
        }

        ResetCode();

        lockPanel.SetActive(true);
        IsOpen = true;

        if (playerController != null)
            playerController.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseLock()
    {
        IsOpen = false;

        lockPanel.SetActive(false);

        if (playerController != null)
            playerController.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void AddColor(string colorName, Color color)
    {
        if (enteredCode.Count >= 4)
            return;

        enteredCode.Add(colorName);

        slots[enteredCode.Count - 1].color = color;

        statusText.text = "ВЫБРАНО: " + enteredCode.Count + "/4";
    }

    private void CheckCode()
    {
        if (enteredCode.Count != 4)
        {
            statusText.text = "ВЫБЕРИТЕ ВСЕ ЧЕТЫРЕ ЦВЕТА";
            return;
        }

        for (int i = 0; i < 4; i++)
        {
            if (enteredCode[i] != correctCode[i])
            {
                statusText.text = "НЕВЕРНЫЙ КОД!";
                return;
            }
        }

        if (targetDoor == null)
        {
            statusText.text = "ОШИБКА: ДВЕРЬ НЕ НАЗНАЧЕНА";
            return;
        }

        targetDoor.UnlockWithCode();

        Debug.Log("Цветовой код принят!");

        CloseLock();
    }

    private void ResetCode()
    {
        enteredCode.Clear();

        foreach (Image slot in slots)
        {
            slot.color = Color.gray;
        }

        statusText.text = "ВЫБЕРИТЕ ЧЕТЫРЕ ЦВЕТА";
    }
}
