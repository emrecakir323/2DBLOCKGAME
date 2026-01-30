using UnityEngine;
using System.Collections.Generic;

public class ObjectPooler : MonoBehaviour
{
    public static ObjectPooler Instance;

    [Header("Pool Settings")]
    public Block prefab;
    public int poolSize = 100; // M*N'den biraz fazla olmasý yeterli

    private Queue<Block> _pool = new Queue<Block>();

    void Awake()
    {
        Instance = this;
        // Baþlangýçta havuzu dolduruyoruz
        for (int i = 0; i < poolSize; i++)
        {
            Block b = Instantiate(prefab, transform);
            b.gameObject.SetActive(false); // Baþlangýçta kapalý
            _pool.Enqueue(b);
        }
    }

    // Havuzdan blok çekme
    public Block GetBlock()
    {
        if (_pool.Count > 0)
        {
            Block b = _pool.Dequeue();
            b.gameObject.SetActive(true);
            return b;
        }
        // Havuz boþalýrsa (beklenmedik durum) yeni oluþtur
        return Instantiate(prefab, transform);
    }

    // Ýþimiz biten bloðu havuza geri gönderme
    public void ReturnBlock(Block b)
    {
        b.gameObject.SetActive(false);
        _pool.Enqueue(b);
    }
}