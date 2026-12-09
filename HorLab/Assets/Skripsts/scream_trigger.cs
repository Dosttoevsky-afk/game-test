using UnityEngine;
using System.Collections.Generic;
using System.Collections;
public class scream_trigger : MonoBehaviour
{
    public GameObject _scream;


    private void OnTriggerEnter(Collider other)
    {
        if(this.CompareTag("scream_trigger") && other.CompareTag("Player"))
        {
            _scream.SetActive(true);
        }
    }

}
