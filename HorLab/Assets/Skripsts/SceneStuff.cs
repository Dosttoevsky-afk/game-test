using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.SceneManagement;

public class SceneStuff : MonoBehaviour
{
    public string sceneName;

    public void GoNextScene()
    {
        SceneManager.LoadScene(sceneName);
    }
}

