using UnityEngine;

// The Animation Events' receiver. Each clip calls Clunk on its own frame:
//   Door_Open  at 0.02 s (frame 1)  "door-open"  the latch lets go
//   Door_Close at 0.58 s (frame 35) "door-shut"  the door meets its frame
// so the sound is the clip's and not the script's: the script sets a bool, and the sound still lands with the door.
public class DoorClunk : MonoBehaviour
{
    [SerializeField] AudioSource source;   // spatial blend 1, on the mixer's SFX group
    [SerializeField] AudioClip latch;
    [SerializeField] AudioClip thud;
    [SerializeField] ParticleSystem dust;

    public void Clunk(string what)
    {
        bool shut = what == "door-shut";
        AudioClip clip = shut ? thud : latch;
        if (source != null && clip != null) source.PlayOneShot(clip, shut ? 1f : 0.6f);
        if (dust != null && shut) dust.Play();
    }
}
