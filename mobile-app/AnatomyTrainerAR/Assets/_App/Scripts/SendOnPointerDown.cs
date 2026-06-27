using UnityEngine;
using UnityEngine.EventSystems;

public class SendOnPointerDown : MonoBehaviour, IPointerDownHandler
{
    public ChatSceneController chat;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (chat != null) chat.OnSend();
    }
}