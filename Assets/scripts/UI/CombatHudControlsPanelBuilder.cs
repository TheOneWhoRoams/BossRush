using UnityEngine;

public static class CombatHudControlsPanelBuilder
{
    private const int HorizontalInset = 102;

    public static GameObject BuildControlsReferenceSlot(Transform parent, ProceduralUiFactory ui)
    {
        GameObject slotObj = new GameObject("ControlsReferenceSlot");
        slotObj.transform.SetParent(parent, false);
        slotObj.AddComponent<RectTransform>();

        UnityEngine.UI.HorizontalLayoutGroup slotLayout = slotObj.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        slotLayout.padding = new RectOffset(HorizontalInset, HorizontalInset, 0, 0);
        slotLayout.childAlignment = TextAnchor.UpperCenter;
        slotLayout.childControlWidth = true;
        slotLayout.childControlHeight = true;
        slotLayout.childForceExpandWidth = true;
        slotLayout.childForceExpandHeight = false;

        RectTransform boxRect = ui.CreatePanel("ControlsReferencePanel", slotObj.transform, new Color(0.04f, 0.028f, 0.028f, 0.78f), false);
        bool appliedControlsFrame = UiSkinService.ApplySmokedBarkPanel(boxRect.GetComponent<UnityEngine.UI.Image>(), 0.86f);
        if (appliedControlsFrame == false)
        {
            CombatHudBarBuilder.AddOutlineBorder(boxRect.gameObject, new Color(0.36f, 0.25f, 0.20f, 0.44f), 1f);
        }

        UnityEngine.UI.VerticalLayoutGroup layout = boxRect.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 7, 8);
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        UnityEngine.UI.Text headerText = ui.CreateHeightLabel(
            "ControlsHeader",
            "CONTROLS",
            boxRect,
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.PauseAccent,
            18f,
            TextAnchor.MiddleLeft
        );
        UiSkinService.EnsureTextShadow(headerText.gameObject, new Color(0f, 0f, 0f, 0.94f), new Vector2(1.2f, -1.2f));

        GameObject columnsObj = new GameObject("ControlsColumns");
        columnsObj.transform.SetParent(boxRect, false);
        columnsObj.AddComponent<RectTransform>();

        UnityEngine.UI.HorizontalLayoutGroup colsLayout = columnsObj.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        colsLayout.spacing = 14f;
        colsLayout.childAlignment = TextAnchor.UpperLeft;
        colsLayout.childControlWidth = true;
        colsLayout.childControlHeight = true;
        colsLayout.childForceExpandWidth = true;
        colsLayout.childForceExpandHeight = false;

        Transform leftColumn = CreateControlsColumn("LeftColumn", columnsObj.transform);
        Transform rightColumn = CreateControlsColumn("RightColumn", columnsObj.transform);

        BuildControlPair(leftColumn, ui, "WASD", "Move");
        BuildControlPair(leftColumn, ui, "LMB", "Light Attack");
        BuildControlPair(leftColumn, ui, "Hold R", "Ranged Shot");
        BuildControlPair(leftColumn, ui, "Shift", "Roll / Sprint");
        BuildControlPair(leftColumn, ui, "Q / MMB", "Lock On");

        BuildControlPair(rightColumn, ui, "Mouse", "Camera");
        BuildControlPair(rightColumn, ui, "Hold RMB", "Charged Heavy");
        BuildControlPair(rightColumn, ui, "Tab", "Heal Flask");
        BuildControlPair(rightColumn, ui, "Space", "Jump");
        BuildControlPair(rightColumn, ui, "Esc", "Pause");

        return slotObj;
    }

    private static Transform CreateControlsColumn(string columnName, Transform parent)
    {
        GameObject colObj = new GameObject(columnName);
        colObj.transform.SetParent(parent, false);
        colObj.AddComponent<RectTransform>();

        UnityEngine.UI.LayoutElement colElement = colObj.AddComponent<UnityEngine.UI.LayoutElement>();
        colElement.preferredWidth = 0f;
        colElement.flexibleWidth = 1f;

        UnityEngine.UI.VerticalLayoutGroup colLayout = colObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        colLayout.spacing = 4f;
        colLayout.childAlignment = TextAnchor.UpperLeft;
        colLayout.childControlWidth = true;
        colLayout.childControlHeight = true;
        colLayout.childForceExpandWidth = true;
        colLayout.childForceExpandHeight = false;

        return colObj.transform;
    }

    private static void BuildControlPair(Transform parent, ProceduralUiFactory ui, string keyLabel, string actionLabel)
    {
        GameObject pair = ui.CreateHorizontalRow("Pair_" + keyLabel, parent, 20f, 8f, Color.clear);

        RectTransform keyBadge = ui.CreatePanel("KeyBadge", pair.transform, new Color(0.14f, 0.095f, 0.09f, 0.92f), false);
        CombatHudBarBuilder.AddOutlineBorder(keyBadge.gameObject, new Color(0.32f, 0.21f, 0.17f, 0.50f), 1f);
        UnityEngine.UI.LayoutElement badgeElement = keyBadge.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        badgeElement.preferredWidth = 88f;
        badgeElement.minWidth = 88f;
        badgeElement.preferredHeight = 20f;

        UnityEngine.UI.Text badgeText = CombatHudBarBuilder.CreateShadowedLabel(
            "KeyText",
            keyBadge,
            ui.UiFont,
            keyLabel,
            CombatHudTheme.CaptionFontSize,
            FontStyle.Bold,
            CombatHudTheme.PrimaryText,
            TextAnchor.MiddleCenter
        );
        ProceduralUiFactory.StretchFull(badgeText.rectTransform);

        UnityEngine.UI.Text actionText = ui.CreateFlexibleLabel(
            "ActionLabel",
            actionLabel,
            pair.transform,
            14,
            FontStyle.Normal,
            CombatHudTheme.PrimaryText,
            TextAnchor.MiddleLeft
        );
        UiSkinService.EnsureTextShadow(actionText.gameObject, new Color(0f, 0f, 0f, 0.94f), new Vector2(1.2f, -1.2f));
    }
}
