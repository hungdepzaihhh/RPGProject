using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SaveScript : MonoBehaviour
{
    public static int pchar = 0;
    public static string pname = "player";
    public static GameObject spawnPoint;
    public static GameObject theTarget;
    public static float manaAmt = 1.0f;
    public static bool invisible = false;

    private static SaveScript instance;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Update is called once per frame
    void Update()
    {
        if (manaAmt < 1.0f)
        {
            manaAmt += 0.04f * Time.deltaTime;
        }
        if (manaAmt <= 0f)
        {
            manaAmt = 0f;
        }
        if (manaAmt < 0.03f)
        {
            invisible = false;
        }
    }
}
