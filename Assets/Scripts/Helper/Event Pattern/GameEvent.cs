using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu (fileName = "GameEvent", menuName = "Game/GameEvent")]
public class GameEvent : ScriptableObject
{
    private List<GameEventListener> listeners = new List<GameEventListener>();

    [SerializeField] //For Debugging Purposes only
    private List<String> listenerNames = new List<String>();

    public void Raise()
    {
        for (int i = listeners.Count - 1; i >= 0; i--)
        {
            listeners[i].OnEventRaised(this);
        }
    }

    public void RegisterListener(GameEventListener listener)
    {
        listeners.Add(listener);
        listenerNames.Add(listener.gameObject.name);
    }

    public void UnregisterListener(GameEventListener listener)
    {
        listeners.Remove(listener);
        listenerNames.Remove(listener.gameObject.name);
    }
}