using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class BlueprintSurfaceTarget : MonoBehaviour, IPointerClickHandler
{
    private RectTransform _surfaceRect;

    public event Action<Vector2> OnSurfaceClicked;
    public event Action<Vector2, Vector2, Camera> OnSurfaceRightClicked;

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

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (OnSurfaceClicked != null)
            {
                OnSurfaceClicked.Invoke(localPoint);
            }
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (OnSurfaceRightClicked != null)
            {
                OnSurfaceRightClicked.Invoke(localPoint, eventData.position, eventData.pressEventCamera);
            }
        }
    }
}
