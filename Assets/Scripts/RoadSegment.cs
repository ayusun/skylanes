using UnityEngine;

public enum TileType
{
    Normal,
    Dark,
    Boost,
    Hazard,
    Obstacle,
    Finish
}

/// <summary>
/// Represents a single tile or segment on the Skylanes track.
/// </summary>
public class RoadSegment : MonoBehaviour
{
    public TileType tileType = TileType.Normal;
    public int laneIndex = 0;
    public int rowIndex = 0;

    private void OnTriggerEnter(Collider other)
    {
        ShipController ship = other.GetComponent<ShipController>();
        if (ship == null)
        {
            ship = other.GetComponentInParent<ShipController>();
        }
        if (ship == null) return;

        switch (tileType)
        {
            case TileType.Boost:
                ship.TriggerBoost();
                break;

            case TileType.Hazard:
                ship.TriggerHazardSlow();
                break;

            case TileType.Obstacle:
                ship.TriggerCrash("Collision with energy barricade!");
                break;

            case TileType.Finish:
                GameManager.Instance.ClearRoad();
                break;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (tileType == TileType.Obstacle)
        {
            ShipController ship = collision.collider.GetComponent<ShipController>();
            if (ship == null) ship = collision.collider.GetComponentInParent<ShipController>();
            if (ship != null)
            {
                ship.TriggerCrash("Collision with energy barricade!");
            }
        }
    }
}
