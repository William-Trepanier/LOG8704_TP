using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Plusieurs informations sur le vaisseau affiché dans des éléments d'interfaces spécifiques
/// </summary>
public class SpaceShipInfo : MonoBehaviour
{
    public TextMeshProUGUI distanceSun;
    public TextMeshProUGUI distanceProxima;
    public TextMeshProUGUI tripProgressText;
    public RectTransform tripProgressBar;
    
    private SpaceShip _spaceShip;

    private Vector2 _progressBarStartPosition;
    private float _progressBarWidth;

    private void Start()
    {
        _spaceShip = GameObject.FindGameObjectWithTag("SpaceShip").GetComponent<SpaceShip>();
        _progressBarStartPosition = tripProgressBar.anchoredPosition;
        _progressBarWidth = tripProgressBar.rect.width;
    }

    private void Update()
    {
        distanceSun.text = _spaceShip.DistanceInfo.label;
        distanceProxima.text = _spaceShip.DestinationInfo.distance.label;
        tripProgressText.text = FrenchUI.Percent(_spaceShip.trip.Progress);
        UpdateProgressBar(_spaceShip.trip.Progress);
    }
    
    private void UpdateProgressBar(float progress)
    {
        var width = Mathf.Clamp01(progress) * _progressBarWidth;
        tripProgressBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        
        var shift = (_progressBarWidth - width) * tripProgressBar.pivot.x;
        tripProgressBar.anchoredPosition = _progressBarStartPosition - new Vector2(shift, 0);
    }
}
