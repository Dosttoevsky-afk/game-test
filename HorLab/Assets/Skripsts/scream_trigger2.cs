using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class scream_trigger2 : MonoBehaviour
{
    public bool isActive = true;
    
    public GameObject pipe_screamer;

    public AudioSource screamSound;

    public void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.CompareTag("Player"))
        {
            if (isActive)
            {
                isActive = false;
                pipe_screamer.SetActive(true);
                StartCoroutine(Timer());
                screamSound.Play();
            }
        }
    }
    IEnumerator Timer()
    {
        yield return new WaitForSeconds(1);
        pipe_screamer.SetActive(false);
    }
}
