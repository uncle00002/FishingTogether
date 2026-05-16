using UnityEngine;

/// <summary>
/// Individual fish swimming behavior in the ocean.
/// </summary>
public class SwimmingFish : MonoBehaviour
{
    public Color FishColor { get; private set; }
    public bool IsHooked { get; private set; }
    public bool IsNibbling { get; private set; }

    float swimSpeed;
    float swimDirection = 1f;
    float verticalWobble;
    float wobbleSpeed;
    float wobbleAmount;
    Vector3 nibbleTarget;
    bool isFleeing;
    float fleeTimer;

    // Bounds
    float minX = -9f;
    float maxX = 9f;
    float minY = -4.5f;
    float maxY = -0.8f;

    float turnCooldown;
    float lifetime;

    FishPool ownerPool;

    // Cache fish sprites by color to avoid creating duplicate textures
    static readonly System.Collections.Generic.Dictionary<Color, Sprite> spriteCache = new();

    public void Initialize(Color color, float speed, Vector3 startPos, float direction)
    {
        FishColor = color;
        swimSpeed = speed;
        swimDirection = direction;
        transform.localPosition = startPos;
        wobbleSpeed = Random.Range(2f, 4f);
        wobbleAmount = Random.Range(0.01f, 0.03f);

        // Create or reuse cached fish sprite
        if (!spriteCache.TryGetValue(color, out var sprite))
        {
            sprite = ProceduralSprites.CreateFishSprite(48, 32, color);
            spriteCache[color] = sprite;
        }
        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -80;

        // Flip based on direction
        transform.localScale = new Vector3(direction > 0 ? -0.5f : 0.5f, 0.5f, 1);
    }

    void Update()
    {
        lifetime += Time.deltaTime;

        if (IsHooked)
        {
            // Fish follows the bobber/line when hooked
            return;
        }

        if (isFleeing)
        {
            UpdateFleeing();
            return;
        }

        if (IsNibbling)
        {
            UpdateNibbling();
            return;
        }

        UpdateSwimming();
    }

    void UpdateSwimming()
    {
        // Horizontal movement
        float x = swimDirection * swimSpeed * Time.deltaTime;

        // Vertical wobble
        verticalWobble += wobbleSpeed * Time.deltaTime;
        float y = Mathf.Sin(verticalWobble) * wobbleAmount;

        transform.Translate(new Vector3(x, y, 0), Space.Self);

        // Turn at bounds
        turnCooldown -= Time.deltaTime;
        if (turnCooldown <= 0)
        {
            if (transform.localPosition.x > maxX || transform.localPosition.x < minX)
            {
                swimDirection *= -1;
                transform.localScale = new Vector3(swimDirection > 0 ? -0.5f : 0.5f, 0.5f, 1);
                turnCooldown = 1f;
            }
        }

        // Random direction change (frame-rate independent: ~12% chance per second)
        if (Random.value < 0.12f * Time.deltaTime)
        {
            swimDirection *= -1;
            transform.localScale = new Vector3(swimDirection > 0 ? -0.5f : 0.5f, 0.5f, 1);
            turnCooldown = 1f;
        }

        // Keep in vertical bounds
        var pos = transform.localPosition;
        pos.y = Mathf.Clamp(pos.y, minY, maxY);
        transform.localPosition = pos;

        // Destroy if too old and off screen
        if (lifetime > 30f && (pos.x < minX - 1 || pos.x > maxX + 1))
            DestroySelf();
    }

    void UpdateNibbling()
    {
        // Swim toward the bobber (nibbleTarget is in local space)
        Vector3 target = nibbleTarget + new Vector3(0, -0.3f, 0);
        transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, swimSpeed * 1.5f * Time.deltaTime);

        // Face the bobber
        float dir = target.x > transform.localPosition.x ? -1f : 1f;
        transform.localScale = new Vector3(dir * 0.5f, 0.5f, 1);

        // Little nibble motion near bobber
        if (Vector3.Distance(transform.localPosition, target) < 0.1f)
        {
            var pos = target;
            pos.x += Mathf.Sin(Time.time * 8f) * 0.05f;
            pos.y += Mathf.Sin(Time.time * 6f) * 0.03f;
            transform.localPosition = pos;
        }
    }

    void UpdateFleeing()
    {
        fleeTimer += Time.deltaTime;
        transform.Translate(Vector3.right * swimDirection * swimSpeed * 3f * Time.deltaTime, Space.Self);

        if (fleeTimer > 2f)
            DestroySelf();
    }

    public void SetNibbling(Vector3 target)
    {
        if (target == Vector3.zero)
        {
            IsNibbling = false;
            return;
        }
        IsNibbling = true;
        nibbleTarget = target;
    }

    public void SetHooked(bool hooked)
    {
        IsHooked = hooked;
        IsNibbling = false;
    }

    public void FleeAway()
    {
        IsNibbling = false;
        isFleeing = true;
        fleeTimer = 0;
        // Flee in opposite direction from current facing
        swimDirection = transform.localScale.x > 0 ? -1f : 1f;
    }

    public void SetOwnerPool(FishPool pool)
    {
        ownerPool = pool;
    }

    public void DestroySelf()
    {
        ownerPool?.OnFishDestroyed();
        Destroy(gameObject);
    }
}
