using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Qud.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Qud.UI.QudBaseMenuController;

// DONE: all menu elements are highlight-able
// DONE: patch Update() for the up and down arrow cases to fix incorrect wrapping
// DONE: fix selected menu item outputting item directly below
// DONE: make all of these exit if it doesn't detect it's from this mod
// DONE: make window readjust size as menu items come and go, add this to onValueChanged handler of inputField
// DONE: add the ability names in the ability menu, look at PlayerTurn for that
// DONE: figure out how to justifyContent: space-between the text on the QudMenuItem.
// DONE: make wait and move menu accessible
// DONE: refine search to exclude \xFF char and keybinds, also make contains > 0 same priority as distance == 0
[HarmonyPatch(typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>), "Update")]
public class UpdatePatch
{
    public static bool Prefix(object __instance)
    {

        var controller = __instance as QudTextMenuController;
        if (controller == null) return true;
        if (controller.inputFields.Count == 0 || controller.menuData.Count == 0) return true; // check if bug conditions are met
        if (ControlManager.isCommandDown("Page Up")) return true;
        if (ControlManager.isCommandDown("Page Down")) return true;
        if (controller.bottomContextOptions.Count > 0 && ControlManager.isCommandDown("Navigate Left")) return true;
        if (controller.bottomContextOptions.Count > 0 && ControlManager.isCommandDown("Navigate Right")) return true;

        var menuItemsField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
            .GetField("menuItems", BindingFlags.NonPublic | BindingFlags.Instance);

        if (menuItemsField == null)
        {
            return true;
        }

        var menuItems = (List<SelectableTextMenuItem>)menuItemsField.GetValue(__instance);

        if (menuItems == null)
        {
            menuItems = new List<SelectableTextMenuItem>();
        }

        if (controller.menuData == null)
        {
            controller.menuData = new List<QudMenuItem>();
        }

        if ((!controller.forceEditorRebuild && !UnityEngine.Application.isPlaying) || !controller.isCurrentWindow())
        {
            return false;
        }

        if (controller.forceEditorRebuild)
        {
            menuItems.Clear();
        }

        controller.forceEditorRebuild = false;
        controller.UpdateButtonLayout();
        if (!UnityEngine.Application.isPlaying || !controller.isCurrentWindow())
        {
            return false;
        }
        if (ControlManager.isCommandDown("Navigate Up"))
        {
            controller.lastEventSource = MenuEventPipeline.KeyboardOrJoystick;
            int newOptionIndex = Math.Min(controller.selectedOption - 1, controller.optionsCount - 1);
            if (controller.selectedOption == 0) // if going up from the input
            {
                if (controller.menuData.Count > 0) controller.selectedOption = Math.Max(0, controller.optionsCount - 1 - controller.bottomContextOptions.Count);
                else controller.selectedOption = Math.Max(0, controller.optionsCount - 1);
            }
            else if (controller.menuData.Count > 0 && controller.selectedOption <= controller.menuData.Count) // if going up from the menu Data
            {
                // if all the way at the top, go to the menu buttons
                if (controller.selectedOption == 1) controller.selectedOption = controller.optionsCount - 1;
                else controller.selectedOption = newOptionIndex;
            }
            else // if going up from the bottom buttons
            {
                // if at the last option before input
                if (controller.selectedOption == controller.optionsCount - controller.bottomContextOptions.Count) controller.selectedOption = 0;
                else controller.selectedOption = newOptionIndex;
            }
        }

        if (ControlManager.isCommandDown("Navigate Down"))
        {
            controller.lastEventSource = MenuEventPipeline.KeyboardOrJoystick;
            int newOptionIndex = Math.Max(0, controller.selectedOption + 1);

            if (controller.selectedOption == 0) // if going down from the input, it'll always be to bottom context buttons
            {
                controller.selectedOption = Math.Max(0, controller.optionsCount - controller.bottomContextOptions.Count);
            }
            else if (controller.menuData.Count > 0 && controller.selectedOption <= controller.menuData.Count) // if going down from the menu Data
            {
                // if all the way at the bottom, go to the input box
                if (controller.selectedOption == controller.menuData.Count) controller.selectedOption = 0;
                else controller.selectedOption = newOptionIndex;
            }
            else // if going down from the bottom buttons
            {
                // if we're at the bottom most button, go back up to the top menu item
                if (controller.selectedOption == controller.optionsCount - 1) controller.selectedOption = controller.inputFields.Count;
                else controller.selectedOption = newOptionIndex;
            }
        }
        if (ControlManager.isCommandDown("Accept"))
        {
            controller.lastEventSource = MenuEventPipeline.KeyboardOrJoystick;
            QudMenuItem? selectedContextButton = controller.GetSelectedContextButton();
            if (selectedContextButton.HasValue) // if it's a bottom context button
            {
                QudMenuItem value = selectedContextButton.Value;
                controller.ActivateContextButton(value, controller.lastEventSource);
            }
            else if (controller.selectedOption >= 0 && controller.selectedOption < controller.optionsCount - controller.bottomContextOptions.Count)
            {
                if (controller.selectedOption < controller.inputFields.Count) controller.Activate(default, MenuEventPipeline.KeyboardOrJoystick); // if it's an input field
                else controller.Activate(controller.menuData[controller.selectedOption - controller.inputFields.Count], MenuEventPipeline.KeyboardOrJoystick); // if it's a menu item
            }
        }

        controller.CheckKeyInteractions(controller.bottomContextOptions, controller.ActivateContextButton);
        return false;
    }
}
[HarmonyPatch(typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>), "selectedOption", MethodType.Setter)]
public class SelectedOptionSetterPatch
{
    public static bool Prefix(object __instance, int value)
    {
        var controller = __instance as QudTextMenuController;
        if (controller == null) return true;
        if (controller.inputFields.Count == 0 || controller.menuData.Count == 0) return true;

        // Get private fields via reflection
        var _selectedOptionField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
            .GetField("_selectedOption", BindingFlags.NonPublic | BindingFlags.Instance);
        var menuItemsField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
            .GetField("menuItems", BindingFlags.NonPublic | BindingFlags.Instance);

        if (_selectedOptionField == null || menuItemsField == null)
        {
            return true;
        }

        int currentSelectedOption = (int)_selectedOptionField.GetValue(__instance);
        var menuItems = (List<SelectableTextMenuItem>)menuItemsField.GetValue(__instance);

        // Handle value == -1
        if (value == -1)
        {
            _selectedOptionField.SetValue(__instance, -1);
            return false;
        }

        // No change, early exit
        if (value == currentSelectedOption)
        {
            return false;
        }

        // Clamp to valid range
        int newSelectedOption = Math.Max(0, Math.Min(controller.optionsCount - 1, value));
        _selectedOptionField.SetValue(__instance, newSelectedOption);

        int num = controller.inputFields?.Count ?? 0;

        var playClickMethod = __instance.GetType().GetMethod("PlayClick", BindingFlags.NonPublic | BindingFlags.Instance);

        // Handle input fields
        if (newSelectedOption < num)
        {
            playClickMethod?.Invoke(__instance, null);
            controller.inputFields[newSelectedOption].Init();
            controller.inputFields[newSelectedOption].selected = true;
        }
        // Handle menu items
        else if (newSelectedOption < menuItems.Count + num)
        {
            int menuIndex = newSelectedOption - num;
            if (controller.menuData != null && menuIndex >= 0 && menuIndex < controller.menuData.Count && menuIndex < menuItems.Count)
            {
                menuItems[menuIndex].selected = true;
                playClickMethod?.Invoke(__instance, null);
                controller.selectHandlers.Invoke(controller.menuData[menuIndex]);
            }
        }
        // Handle bottom context buttons
        else
        {
            int buttonIndex = newSelectedOption - menuItems.Count - num;

            if (controller.menuBottomContext.buttons != null && buttonIndex >= 0 && buttonIndex < controller.menuBottomContext.buttons.Count)
            {
                playClickMethod?.Invoke(__instance, null);
                controller.menuBottomContext.buttons[buttonIndex].selected = true;
            }
        }

        return false;
    }
}

[HarmonyPatch(typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>), "SetSelected")]
public class SetSelectedPatch
{
    public static bool Prefix(object __instance, ControlledSelectable item, QudBaseMenuController.MenuEventPipeline pipeline)
    {
        try
        {
            var controller = __instance as QudTextMenuController;
            if (controller == null) return true;
            if (controller.inputFields.Count == 0 || controller.menuData.Count == 0) return true;
            var _selectedOptionField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
                .GetField("_selectedOption", BindingFlags.NonPublic | BindingFlags.Instance);
            var menuItemsField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
                .GetField("menuItems", BindingFlags.NonPublic | BindingFlags.Instance);
            var lastEventSourceField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
                .GetField("lastEventSource", BindingFlags.NonPublic | BindingFlags.Instance);

            if (_selectedOptionField == null || menuItemsField == null)
            {
                return true;
            }

            var menuItems = (List<SelectableTextMenuItem>)menuItemsField.GetValue(__instance);
            if (menuItems == null)
            {
                return true;
            }

            lastEventSourceField?.SetValue(__instance, pipeline);

            // Check if this is from isCurrentWindow
            var isCurrentWindowField = __instance.GetType().GetField("isCurrentWindow", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
            var isCurrentWindow = isCurrentWindowField?.GetValue(__instance) as Func<bool>;
            if (isCurrentWindow != null && !isCurrentWindow())
            {
                return false;
            }

            int num = controller.inputFields?.Count ?? 0;
            var playClickMethod = __instance.GetType().GetMethod("PlayClick", BindingFlags.NonPublic | BindingFlags.Instance);

            // Handle bottom context buttons
            if (controller.menuBottomContext.buttons != null && controller.menuBottomContext.buttons.Contains(item as SelectableTextMenuItem))
            {
                int buttonIndex = controller.menuBottomContext.buttons.IndexOf((SelectableTextMenuItem)item);

                if (buttonIndex >= 0 && buttonIndex < controller.menuBottomContext.buttons.Count)
                {
                    playClickMethod?.Invoke(__instance, null);
                    _selectedOptionField.SetValue(__instance, num + menuItems.Count + buttonIndex);
                    return false;
                }
                else
                {
                    return false;
                }
            }

            // Handle regular menu items
            int itemIndex = -1;
            try
            {
                itemIndex = menuItems.IndexOf((SelectableTextMenuItem)item);
            }
            catch (Exception ex)
            {
                XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Error in IndexOf: {ex.Message}");
                return false;
            }

            if (itemIndex < 0)
            {
                return false;
            }

            if (controller.menuData == null)
            {
                return false;
            }

            if (itemIndex >= controller.menuData.Count)
            {
                return false;
            }

            // Set the selected option
            _selectedOptionField.SetValue(__instance, num + itemIndex);

            // Play click
            playClickMethod?.Invoke(__instance, null);

            // Invoke handler - THIS IS THE FIX
            controller.selectHandlers.Invoke(controller.menuData[itemIndex]);

            return false;
        }
        catch (Exception ex)
        {
            XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] EXCEPTION: {ex.Message}\n{ex.StackTrace}");
            return true; // Fall back to original on error
        }
    }
}