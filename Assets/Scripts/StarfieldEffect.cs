using UnityEngine;

/// <summary>
/// Generates an infinite deep space starfield that wraps around the player ship.
/// Creates the iconic retro space velocity illusion.
/// </summary>
public class StarfieldEffect : MonoBehaviour
{
    public int starCount = 350;
    public float fieldRadius = 60f;
    public float fieldDepth = 90f;
    public Sprite starSprite;

    private ParticleSystem particleSys;
    private ParticleSystem.Particle[] stars;
    private Transform playerTransform;

    private void Start()
    {
        if (ShipController.Instance != null)
        {
            playerTransform = ShipController.Instance.transform;
        }

        SetupParticleSystem();
        SpawnStars();
    }

    private void SetupParticleSystem()
    {
        particleSys = GetComponent<ParticleSystem>();
        if (particleSys == null)
        {
            particleSys = gameObject.AddComponent<ParticleSystem>();
        }

        var main = particleSys.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = starCount;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = particleSys.emission;
        emission.enabled = false;

        var shape = particleSys.shape;
        shape.enabled = false;

        ParticleSystemRenderer rend = GetComponent<ParticleSystemRenderer>();
        if (rend != null)
        {
            Shader s = Shader.Find("Particles/Standard Unlit") 
                ?? Shader.Find("Mobile/Particles/Additive") 
                ?? Shader.Find("Sprites/Default") 
                ?? Shader.Find("Standard");
            Material mat = new Material(s);
            if (starSprite == null)
            {
                starSprite = ShipController.LoadSpriteResourceOrFile("star_particle.png");
            }
            if (starSprite != null && starSprite.texture != null)
            {
                mat.mainTexture = starSprite.texture;
            }
            rend.material = mat;
        }
    }

    private void SpawnStars()
    {
        stars = new ParticleSystem.Particle[starCount];
        Vector3 center = (playerTransform != null) ? playerTransform.position : transform.position;

        for (int i = 0; i < starCount; i++)
        {
            Vector3 pos = center + new Vector3(
                Random.Range(-fieldRadius, fieldRadius),
                Random.Range(-fieldRadius * 0.5f, fieldRadius),
                Random.Range(-10f, fieldDepth)
            );

            stars[i].position = pos;
            stars[i].startSize = Random.Range(0.12f, 0.45f);
            
            // Random vibrant cosmic tint
            Color starCol = Color.white;
            float roll = Random.value;
            if (roll < 0.25f) starCol = new Color(0.4f, 0.8f, 1f);       // Cyan star
            else if (roll < 0.45f) starCol = new Color(1f, 0.7f, 0.3f);  // Amber star
            else if (roll < 0.65f) starCol = new Color(0.9f, 0.5f, 1f);  // Violet star
            
            starCol.a = Random.Range(0.6f, 1f);
            stars[i].startColor = starCol;
        }

        particleSys.SetParticles(stars, starCount);
    }

    private void LateUpdate()
    {
        if (playerTransform == null)
        {
            if (ShipController.Instance != null) playerTransform = ShipController.Instance.transform;
            if (playerTransform == null) return;
        }

        Vector3 center = playerTransform.position;

        for (int i = 0; i < starCount; i++)
        {
            Vector3 pos = stars[i].position;

            // If star falls behind camera, wrap forward ahead of ship
            if (pos.z < center.z - 15f)
            {
                pos.z += fieldDepth;
                pos.x = center.x + Random.Range(-fieldRadius, fieldRadius);
                pos.y = center.y + Random.Range(-fieldRadius * 0.4f, fieldRadius);
            }
            // If ship moves laterally, wrap lateral bounds
            if (Mathf.Abs(pos.x - center.x) > fieldRadius)
            {
                pos.x = center.x + (Mathf.Sign(pos.x - center.x) * -fieldRadius * 0.95f);
            }

            stars[i].position = pos;
        }

        particleSys.SetParticles(stars, starCount);
    }
}
