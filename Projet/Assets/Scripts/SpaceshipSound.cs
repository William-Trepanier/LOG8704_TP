using UnityEngine;

/// <summary>
/// Contrôle le son du moteur du vaisseau selon la force du throttle.
/// </summary>
public class SpaceShipSound : MonoBehaviour
{
    public AudioSource sound;
    public float minPitch = 0;
    public float maxPitch = 2;
    
    private SpaceShip _spaceShip;

    void Start()
    {
        _spaceShip = GameObject.FindGameObjectWithTag("SpaceShip").GetComponent<SpaceShip>();
    }

    void Update()
    {
        UpdatePitch(Mathf.Abs(_spaceShip.EngineThrottle));
    }
    
    /// <summary>
    /// Met à jour le pitch du son du vaisseau selon son pourcentage de la vitesse de la lumière
    /// </summary>
    private void UpdatePitch(float throttle)
    {
        sound.pitch = throttle * (maxPitch - minPitch) + minPitch;
    }
}
