using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class screamer : MonoBehaviour
{
    public AudioSource myFx;
    public AudioClip ClipFx;

    private void OnTriggerEnter(Collider other)
    {
        if(this.CompareTag("screamer") && other.CompareTag("Player"))
        {
            myFx.PlayOneShot(ClipFx);
        }
    }
}
