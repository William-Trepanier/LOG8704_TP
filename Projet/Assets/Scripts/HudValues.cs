using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class HudValues : MonoBehaviour
{
    [Header("Values (the big texts, not the labels)")]
    public TextMeshProUGUI speed;
    public TextMeshProUGUI shipTime;
    public TextMeshProUGUI earthTime;
    public TextMeshProUGUI elapsedShip;

    [Header("Optional")]
    public TextMeshProUGUI progressText;
    public Image progressFill;
    public TextMeshProUGUI infoText;

    private SpaceShip _ship;
    private double _startShip;

    private void Start()
    {
        var go = GameObject.FindGameObjectWithTag("SpaceShip");
        if (go) _ship = go.GetComponent<SpaceShip>();
        if (!_ship)
        {
            Debug.LogWarning("HudValues: no object with tag 'SpaceShip' found.", this);
            enabled = false;
            return;
        }
        _startShip = _ship.ShipTimeInfo.seconds;
    }

    private void Update()
    {
        if (speed) speed.text = _ship.SpeedInfo.label;
        if (shipTime) shipTime.text = _ship.ShipTimeInfo.label;
        if (earthTime) earthTime.text = _ship.EarthTimeInfo.label;
        if (elapsedShip) elapsedShip.text = new TimeInfo(_startShip, _ship.ShipTimeInfo.seconds - _startShip).label;

        if (progressFill || progressText)
        {
            var progress = Mathf.Clamp01(_ship.DestinationInfo.timeProgression);
            if (progressFill) progressFill.fillAmount = progress;
            if (progressText) progressText.text = FrenchUI.Percent(progress);
        }

        if (infoText)
        {
            var c = (float)_ship.SpeedInfo.Get(SpeedScale.Beta); 
            infoText.text =
                c < 1 ? "Aucun effet visible sur les étoiles. Vous semblez immobile." :
                c < 10 ? "Le Soleil s'éloigne. Les étoiles défilent lentement." :
                c < 30 ? "L'aberration concentre les étoiles vers l'avant. Les étoiles rouges deviennent orangées, puis blanches." :
                c < 50 ? "L'aberration s'accentue. À 50 %, les étoiles se trouvent dans un cône de 60° à l'avant. Les couleurs virent au bleu." :
                c < 90 ? "Les étoiles forment un disque à l'avant. L'horloge du vaisseau retarde sur celle de la Terre." :
                         "Les étoiles sortent du spectre visible. Le rayonnement cosmologique forme un disque lumineux.";
        }
    }
}
