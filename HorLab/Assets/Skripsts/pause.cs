
using UnityEngine;
using UnityEngine.SceneManagement;

public class pause : MonoBehaviour
{
    public GameObject pausemenu;
    public string sceneName;
    public bool toggle;
    public FirstPersonController playerScript;

    [Header("Кодовый замок")]
    public ColorCodeLock colorCodeLock;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Если открыт кодовый замок — сначала закрываем его.
            if (colorCodeLock != null && colorCodeLock.IsOpen)
            {
                colorCodeLock.CloseLock();
                return;
            }

            // Если замок закрыт — переключаем обычную паузу.
            toggle = !toggle;

            if (toggle == false)
            {
                pausemenu.SetActive(false);
                AudioListener.pause = false;
                Time.timeScale = 1;

                playerScript.enabled = true;
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
            else
            {
                pausemenu.SetActive(true);
                AudioListener.pause = true;
                Time.timeScale = 0;

                playerScript.enabled = false;
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }
    }

    public void resumeGame()
    {
        toggle = false;
        pausemenu.SetActive(false);
        AudioListener.pause = false;
        Time.timeScale = 1;

        playerScript.enabled = true;
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    public void quitToMenu()
    {
        Time.timeScale = 1;
        AudioListener.pause = false;
        SceneManager.LoadScene(sceneName);
    }

    public void quitToDesctop()
    {
        Time.timeScale = 1;
        AudioListener.pause = false;
        Debug.Log("the game will quit");
        Application.Quit();
    }
}
