using UnityEngine;

public class BlastParticle : MonoBehaviour
{
    private SpriteRenderer _renderer;
    private Vector3 _velocity;
    private float _gravity = 8.0f;
    private float _lifeTime = 0.45f;
    private float _elapsed = 0f;
    private float _rotationSpeed;

    void Awake()
    {
        _renderer = gameObject.AddComponent<SpriteRenderer>();
        // Ekranda en üstte gözükmesi için sortingOrder'ı yüksek yapıyoruz
        _renderer.sortingOrder = 10;
    }

    public void Initialize(Sprite sprite, Color color, Vector3 startPos)
    {
        transform.position = startPos;
        _renderer.sprite = sprite;
        _renderer.color = color;
        
        // Rastgele başlangıç boyutu
        float startScale = Random.Range(0.18f, 0.28f);
        transform.localScale = new Vector3(startScale, startScale, 1f);

        // Patlama yönü (yukarı doğru hafif eğilimli)
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float speed = Random.Range(4f, 8f);
        _velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) + 0.6f, 0f).normalized * speed;

        // Kendi etrafında dönme hızı
        _rotationSpeed = Random.Range(-400f, 400f);
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        if (_elapsed >= _lifeTime)
        {
            Destroy(gameObject);
            return;
        }

        // Yerçekimi ve sürtünme simülasyonu
        _velocity.y -= _gravity * Time.deltaTime;
        _velocity *= (1f - 1.5f * Time.deltaTime);
        transform.position += _velocity * Time.deltaTime;

        // Dönüş hareketi
        transform.Rotate(Vector3.forward, _rotationSpeed * Time.deltaTime);

        // Şeffaflaşma ve küçülme
        float t = _elapsed / _lifeTime;
        Color c = _renderer.color;
        c.a = Mathf.Lerp(1f, 0f, t);
        _renderer.color = c;

        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.zero, t * 0.15f);
    }
}


public class BlastShockwave : MonoBehaviour
{
    private SpriteRenderer _renderer;
    private float _duration = 0.25f;
    private float _elapsed = 0f;
    private Vector3 _targetScale = new Vector3(4f, 4f, 1f);

    void Awake()
    {
        _renderer = gameObject.AddComponent<SpriteRenderer>();
        _renderer.sortingOrder = 9; // Behind particles, in front of blocks
    }

    public void Initialize(Sprite sprite, Color color, Vector3 pos)
    {
        transform.position = pos;
        _renderer.sprite = sprite;
        _renderer.color = color;
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        if (_elapsed >= _duration)
        {
            Destroy(gameObject);
            return;
        }

        float t = _elapsed / _duration;
        transform.localScale = Vector3.Lerp(Vector3.zero, _targetScale, t);
        
        Color c = _renderer.color;
        c.a = Mathf.Lerp(0.7f, 0f, t);
        _renderer.color = c;
    }
}