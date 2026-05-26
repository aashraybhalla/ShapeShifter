using UnityEngine;

public class PersistentSingleton<T> : MonoBehaviour where T : Component
{
    public bool AutoUnparentOnAwake = true;
    public bool shouldBePersistent = true;

    protected static T instance;

    public static bool HasInstance => instance != null;
    public static T Current() => instance;

    public static T Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<T>();
                if (instance == null)
                {
                    GameObject obj = new GameObject
                    {
                        name = typeof(T).Name + "AutoCreated"
                    };
                    instance = obj.AddComponent<T>();
                }
            }

            return instance;
        }
    }

    /// <summary>
    /// Make sure to call base.Awake() in override if you need awake.
    /// </summary>
    protected virtual void Awake()
    {
        InitializeSingleton();
    }

    protected virtual void InitializeSingleton()
    {
        if (!Application.isPlaying) return;

        if (AutoUnparentOnAwake)
        {
            transform.SetParent(null);
        }

        if (!shouldBePersistent)
        {
            instance = this as T;
        }
        else
        {
            if (instance == null)
            {
                instance = this as T;
               // Debug.Log("Singleton Instance set to " + instance.name);
                DontDestroyOnLoad(transform.gameObject);
                enabled = true;
            }
            else
            {
                if (this != instance)
                {
                    Destroy(this.gameObject);
                }
            }
        }
    }
}