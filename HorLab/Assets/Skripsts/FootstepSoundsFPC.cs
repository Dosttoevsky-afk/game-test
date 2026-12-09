using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class FootstepSoundsFPC : MonoBehaviour
{
    public AudioSource footstepwalk, footstepsprint;
    public bool sprinting;

    void Update()
    {
        if(Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D))
        {
            if (Input.GetKey(KeyCode.LeftShift))
            {
                sprinting = true;
            }
            if (Input.GetKeyUp(KeyCode.LeftShift))
            {
                sprinting = false;
            }
            if (sprinting == true)
            {
                footstepwalk.enabled = false;
                footstepsprint.enabled = true;
            }
            if (sprinting == false)
            {
                footstepwalk.enabled = true;
                footstepsprint.enabled = false;
            }
        }
        else
        {
            footstepwalk.enabled = false;
            footstepsprint.enabled = false;
            sprinting = false;
        }
    }
}
