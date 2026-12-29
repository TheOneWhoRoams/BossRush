using UnityEngine;
using UnityEngine.EventSystems;

public class BossBuilderTooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private BossBuilderTooltipOverlay _overlay;
    private string _title = "";
    private string _body = "";

    public string Title
    {
        get { return _title; }
    }

    public string Body
    {
        get { return _body; }
    }

    public void Configure(BossBuilderTooltipOverlay overlay, string title, string body)
    {
        _overlay = overlay;
        _title = title;
        _body = body;
    }

    public void UpdateContent(string title, string body)
    {
        if (_title == title && _body == body)
        {
            return;
        }

        _title = title;
        _body = body;
        if (_overlay != null)
        {
            _overlay.NotifyTargetContentChanged(this);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_overlay != null)
        {
            _overlay.NotifyPointerEnter(this);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_overlay != null)
        {
            _overlay.NotifyPointerExit(this);
        }
    }

    private void OnDisable()
    {
        if (_overlay != null)
        {
            _overlay.NotifyPointerExit(this);
        }
    }

    public static BossBuilderTooltipTarget Attach(
        GameObject targetObject,
        BossBuilderTooltipOverlay overlay,
        string title,
        string body)
    {
        if (targetObject == null || overlay == null)
        {
            return null;
        }

        BossBuilderTooltipTarget target = targetObject.GetComponent<BossBuilderTooltipTarget>();
        if (target == null)
        {
            target = targetObject.AddComponent<BossBuilderTooltipTarget>();
        }

        target.Configure(overlay, title, body);
        return target;
    }
}
