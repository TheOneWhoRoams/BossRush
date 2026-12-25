using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class BlueprintSurfaceTarget : MonoBehaviour, IPointerClickHandler
{
    private RectTransform _surfaceRect;

    public event Action<Vector2> OnSurfaceClicked;

    private void Awake()
    {
        _surfaceRect = GetComponent<RectTransform>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData == null)
        {
            return;
        }

        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        if (_surfaceRect == null)
        {
            _surfaceRect = GetComponent<RectTransform>();
        }

        if (_surfaceRect == null)
        {
            return;
        }

        Vector2 localPoint;
        bool converted = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _surfaceRect,
            eventData.position,
            eventData.pressEventCamera,
            out localPoint
        );

        if (converted == false)
        {
            return;
        }

        if (OnSurfaceClicked != null)
        {
            OnSurfaceClicked.Invoke(localPoint);
        }
    }
}
