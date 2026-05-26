using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;


public class GameEventListener : MonoBehaviour
{
    [Serializable]
    public class EventResponse
    {
        public GameEvent gameEvent;
        public UnityEvent response;
    }

    [SerializeField] 
    private List<EventResponse> eventResponses = new List<EventResponse>();

    private void OnEnable()
    {
        foreach (var eventResponse in eventResponses)
        {
            if (eventResponse.gameEvent != null)
            {
                eventResponse.gameEvent.RegisterListener(this);
            }
        }
    }

    private void OnDisable()
    {
        foreach (var eventResponse in eventResponses)
        {
            if (eventResponse.gameEvent != null)
            {
                eventResponse.gameEvent.UnregisterListener(this);
            }
        }
    }

    public void OnEventRaised(GameEvent raisedEvent)
    {
        foreach (var eventResponse in eventResponses)
        {
            if (eventResponse.gameEvent == raisedEvent)
            {
                eventResponse.response.Invoke();
            }
        }
    }
}