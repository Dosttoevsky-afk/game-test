using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class win : MonoBehaviour
{
    public string SceneName;
    public float waitTime;

    void Start()
    {
        StartCoroutine(loadToMenu());
        Cursor.lockState = CursorLockMode.None;
    }
    IEnumerator loadToMenu()
    {
        yield return new WaitForSeconds(waitTime);
        SceneManager.LoadScene(SceneName);
    }
}
