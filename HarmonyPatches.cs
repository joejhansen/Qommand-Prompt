using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Qud.UI;
using XRL.Messages;
using static Qud.UI.QudBaseMenuController;


[HarmonyPatch(typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>), "Update")]
public class UpdatePatch {
    public static bool Prefix(object __instance) {

        var controller = __instance as QudTextMenuController;
        if (controller == null) return true;
        if (controller.inputFields.Count == 0 || controller.menuData.Count == 0) return true; // check if bug conditions are met
        if (ControlManager.isCommandDown("Page Up")) return true;
        if (ControlManager.isCommandDown("Page Down")) return true;
        if (controller.bottomContextOptions.Count > 0 && ControlManager.isCommandDown("Navigate Left")) return true;
        if (controller.bottomContextOptions.Count > 0 && ControlManager.isCommandDown("Navigate Right")) return true;

        var menuItemsField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
            .GetField("menuItems", BindingFlags.NonPublic | BindingFlags.Instance);

        if (menuItemsField == null) return true;

        var menuItems = (List<SelectableTextMenuItem>)menuItemsField.GetValue(__instance);

        if (menuItems == null) menuItems = new List<SelectableTextMenuItem>();

        if (controller.menuData == null) controller.menuData = new List<QudMenuItem>();

        if ((!controller.forceEditorRebuild && !UnityEngine.Application.isPlaying) || !controller.isCurrentWindow()) return false;

        if (controller.forceEditorRebuild) menuItems.Clear();

        controller.forceEditorRebuild = false;
        controller.UpdateButtonLayout();

        if (!UnityEngine.Application.isPlaying || !controller.isCurrentWindow()) return false;

        if (ControlManager.isCommandDown("Navigate Up")) {
            controller.lastEventSource = MenuEventPipeline.KeyboardOrJoystick;
            int newOptionIndex = Math.Min(controller.selectedOption - 1, controller.optionsCount - 1);
            // if going up from the input
            if (controller.selectedOption == 0) {
               controller.selectedOption = controller.optionsCount - 1 - controller.bottomContextOptions.Count;
            }
            // if going up from the menu Data
            else if (controller.selectedOption < controller.optionsCount - controller.bottomContextOptions.Count) {
                // if all the way at the top, go to the menu buttons
                if (controller.selectedOption == controller.inputFields.Count) controller.selectedOption = controller.optionsCount - 1;
                else controller.selectedOption = newOptionIndex;
            }
            // if going up from the bottom buttons
            else {
                // if at the last option before input
                if (controller.selectedOption == controller.optionsCount - controller.bottomContextOptions.Count) controller.selectedOption = 0;
                else controller.selectedOption = newOptionIndex;
            }
        }

        if (ControlManager.isCommandDown("Navigate Down")) {
            controller.lastEventSource = MenuEventPipeline.KeyboardOrJoystick;
            int newOptionIndex = Math.Max(0, controller.selectedOption + 1);

            // if going down from the input, it'll always be to bottom context buttons
            if (controller.selectedOption == 0) {
                controller.selectedOption = controller.optionsCount - controller.bottomContextOptions.Count;
            }
            // if going down from the menu Data
            else if (controller.selectedOption < controller.optionsCount - controller.bottomContextOptions.Count) {
                // if all the way at the bottom, go to the input box
                if (controller.selectedOption == controller.menuData.Count) controller.selectedOption = 0;
                else controller.selectedOption = newOptionIndex;
            }
            // if going down from the bottom buttons
            else {
                // if we're at the bottom most button, go back up to the top menu item
                if (controller.selectedOption == controller.optionsCount - 1) {  controller.selectedOption = controller.inputFields.Count; }
                else controller.selectedOption = newOptionIndex;
            }
        }

        if (ControlManager.isCommandDown("Accept")) {
            controller.lastEventSource = MenuEventPipeline.KeyboardOrJoystick;
            QudMenuItem? selectedContextButton = controller.GetSelectedContextButton();
            if (selectedContextButton.HasValue) { // if it's a bottom context button
                QudMenuItem value = selectedContextButton.Value;
                controller.ActivateContextButton(value, controller.lastEventSource);
            } else if (controller.selectedOption >= 0 && controller.selectedOption < controller.optionsCount - controller.bottomContextOptions.Count) {
                if (controller.selectedOption < controller.inputFields.Count) controller.Activate(default, MenuEventPipeline.KeyboardOrJoystick); // if it's an input field
                else controller.Activate(controller.menuData[controller.selectedOption - controller.inputFields.Count], MenuEventPipeline.KeyboardOrJoystick); // if it's a menu item
            }
        }

        controller.CheckKeyInteractions(controller.bottomContextOptions, controller.ActivateContextButton);
        return false;
    }
}

//[HarmonyPatch(typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>), "selectedOption", MethodType.Setter)]
//public class SelectedOptionSetterPatch {
//    public static bool Prefix(object __instance, int value) {
//        return true; // turns out this func is fine?
//        var controller = __instance as QudTextMenuController;
//        if (controller == null) return true;
//        if (controller.inputFields.Count == 0 || controller.menuData.Count == 0) return true; // check if bug conditions are met

//        var _selectedOptionField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
//            .GetField("_selectedOption", BindingFlags.NonPublic | BindingFlags.Instance);
//        var menuItemsField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
//            .GetField("menuItems", BindingFlags.NonPublic | BindingFlags.Instance);

//        if (_selectedOptionField == null || menuItemsField == null) return true;

//        int currentSelectedOption = (int)_selectedOptionField.GetValue(__instance);
//        var menuItems = (List<SelectableTextMenuItem>)menuItemsField.GetValue(__instance);

//        if (value == -1) {
//            _selectedOptionField.SetValue(__instance, -1);
//            return false;
//        }

//        if (value == currentSelectedOption) return false;

//        int newSelectedOption = Math.Max(0, Math.Min(controller.optionsCount - 1, value));
//        _selectedOptionField.SetValue(__instance, newSelectedOption);

//        int num = controller.inputFields?.Count ?? 0;

//        var playClickMethod = __instance.GetType().GetMethod("PlayClick", BindingFlags.NonPublic | BindingFlags.Instance);

//        if (newSelectedOption < num) {
//            playClickMethod?.Invoke(__instance, null);
//            controller.inputFields[newSelectedOption].Init();
//            controller.inputFields[newSelectedOption].selected = true;
//        }
//        else if (newSelectedOption < menuItems.Count + num) {
//            int menuIndex = newSelectedOption - num;
//            if (controller.menuData != null && menuIndex >= 0 && menuIndex < controller.menuData.Count && menuIndex < menuItems.Count) {
//                menuItems[menuIndex].selected = true;
//                playClickMethod?.Invoke(__instance, null);
//                controller.selectHandlers.Invoke(controller.menuData[menuIndex]);
//            }
//        }
//        else {
//            int buttonIndex = newSelectedOption - menuItems.Count - num;

//            if (controller.menuBottomContext.buttons != null && buttonIndex >= 0 && buttonIndex < controller.menuBottomContext.buttons.Count) {
//                playClickMethod?.Invoke(__instance, null);
//                controller.menuBottomContext.buttons[buttonIndex].selected = true;
//            }
//        }

//        return false;
//    }
//}

[HarmonyPatch(typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>), "SetSelected")]
public class SetSelectedPatch {
    public static bool Prefix(object __instance, ControlledSelectable item, QudBaseMenuController.MenuEventPipeline pipeline) {
        try {
            var controller = __instance as QudTextMenuController;
            if (controller == null) return true;
            if (controller.inputFields.Count == 0 || controller.menuData.Count == 0) return true;
            var _selectedOptionField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
                .GetField("_selectedOption", BindingFlags.NonPublic | BindingFlags.Instance);
            var menuItemsField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
                .GetField("menuItems", BindingFlags.NonPublic | BindingFlags.Instance);
            var lastEventSourceField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
                .GetField("lastEventSource", BindingFlags.NonPublic | BindingFlags.Instance);

            if (_selectedOptionField == null || menuItemsField == null) return true;

            var menuItems = (List<SelectableTextMenuItem>)menuItemsField.GetValue(__instance);
            if (menuItems == null) return true;
            //for (int i = 0; i < menuItems.Count; i++) {
            //    MessageQueue.AddPlayerMessage(menuItems[i].itemText);
            //}
            //if (menuItems.Count != controller.menuData.Count) {

            //    MessageQueue.AddPlayerMessage("Input fields is apart of menuitems");
            //}
            lastEventSourceField?.SetValue(__instance, pipeline);

            var isCurrentWindowField = __instance.GetType().GetField("isCurrentWindow", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
            var isCurrentWindow = isCurrentWindowField?.GetValue(__instance) as Func<bool>;
            if (isCurrentWindow != null && !isCurrentWindow()) return false;

            int numInputFields = controller.inputFields?.Count ?? 0;
            var playClickMethod = __instance.GetType().GetMethod("PlayClick", BindingFlags.NonPublic | BindingFlags.Instance);

            if (controller.menuBottomContext.buttons != null && controller.menuBottomContext.buttons.Contains(item as SelectableTextMenuItem)) {
                int buttonIndex = controller.menuBottomContext.buttons.IndexOf((SelectableTextMenuItem)item);

                if (buttonIndex >= 0 && buttonIndex < controller.menuBottomContext.buttons.Count) {
                    playClickMethod?.Invoke(__instance, null);
                    _selectedOptionField.SetValue(__instance, numInputFields + controller.menuData.Count + buttonIndex);
                    return false;
                } else {
                    return false;
                }
            }

            int itemIndex = -1;
            try {
                itemIndex = menuItems.IndexOf((SelectableTextMenuItem)item);
            } catch (Exception ex) {
                XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Error in IndexOf: {ex.Message}");
                return false;
            }

            if (itemIndex < 0) return false;

            if (controller.menuData == null) return false;

            if (itemIndex >= controller.menuData.Count) return false;

            _selectedOptionField.SetValue(__instance, numInputFields + itemIndex);

            playClickMethod?.Invoke(__instance, null);

            controller.selectHandlers.Invoke(controller.menuData[itemIndex]);

            return false;
        } catch (Exception ex) {
            XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] EXCEPTION: {ex.Message}\n{ex.StackTrace}");
            return true;
        }
    }
}